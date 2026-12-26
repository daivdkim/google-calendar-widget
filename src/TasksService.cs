using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace GoogleCalendarWidget
{
    public class TasksService
    {
        private readonly GoogleCalendarApp _app;
        private readonly Action<Dictionary<string, object>> _onStateChanged;
        private readonly string _dataDir;
        private readonly string _credPath;
        private readonly string _tokenPath;
        private readonly string _tokenDatPath;
        private readonly string _cachePath;

        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly object _authLock = new object();
        private readonly object _stateLock = new object();
        private readonly object _queueLock = new object();

        private string _clientId = "";
        private string _clientSecret = "";
        private string _accessToken = "";
        private string _refreshToken = "";
        private DateTime _expiresAtUtc = DateTime.MinValue;
        private bool _authLoaded = false;

        private Dictionary<string, object> _header = new Dictionary<string, object>();
        private List<Dictionary<string, object>> _items = new List<Dictionary<string, object>>();
        private Dictionary<string, string> _idmap = new Dictionary<string, string>();
        private HashSet<string> _cancelledLocalKeys = new HashSet<string>();
        private string _lastStatus = "";

        private readonly Queue<string> _opQueue = new Queue<string>();
        private readonly AutoResetEvent _opSignal = new AutoResetEvent(false);
        private Thread _workerThread;
        private volatile bool _stopping = false;
        private volatile bool _opBusy = false;
        private DateTime _lastAutoRefreshUtc = DateTime.MinValue;

        public TasksService(GoogleCalendarApp app, Action<Dictionary<string, object>> onStateChanged)
        {
            _app = app;
            _onStateChanged = onStateChanged;
            _json.MaxJsonLength = 16 * 1024 * 1024;
            _dataDir = Path.Combine(_app.DataDir, "tasks");
            Directory.CreateDirectory(_dataDir);
            _credPath = Path.Combine(_dataDir, "credentials.json");
            _tokenPath = Path.Combine(_dataDir, "token.json");
            _tokenDatPath = Path.Combine(_dataDir, "token.dat");
            _cachePath = Path.Combine(_dataDir, "tasks_cache.json");
        }

        public void Start()
        {
            LoadCache();
            if (_workerThread == null)
            {
                _stopping = false;
                _workerThread = new Thread(WorkerLoop);
                _workerThread.IsBackground = true;
                _workerThread.Name = "GoogleCalendarWidget.TasksWorker";
                _workerThread.Start();
            }
            EnqueueOp("refresh");
        }

        public void Stop()
        {
            _stopping = true;
            _opSignal.Set();
            if (_workerThread != null && _workerThread.IsAlive)
            {
                try { _workerThread.Join(1000); } catch { }
            }
            _workerThread = null;
        }

        public void RefreshNow()
        {
            EnqueueOp("refresh");
        }

        public void ResetAuthAndRefresh()
        {
            lock (_authLock)
            {
                _authLoaded = false;
                _accessToken = "";
                _expiresAtUtc = DateTime.MinValue;
            }
            _lastAutoRefreshUtc = DateTime.MinValue;
            EnqueueOp("refresh");
        }

        public void AutoRefresh()
        {
            if ((DateTime.UtcNow - _lastAutoRefreshUtc).TotalSeconds < 8.0) return;
            bool busy;
            lock (_queueLock) { busy = _opBusy || _opQueue.Count > 0; }
            if (busy) return;
            _lastAutoRefreshUtc = DateTime.UtcNow;
            EnqueueOp("refresh");
        }

        public void EnqueueOp(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            lock (_queueLock)
            {
                _opQueue.Enqueue(payload);
            }
            _opSignal.Set();
        }

        public void CancelAdd(string localKey)
        {
            string lk = (localKey ?? "").Trim();
            if (string.IsNullOrEmpty(lk)) return;
            lock (_stateLock)
            {
                _cancelledLocalKeys.Add(lk);
            }
            _app.Log("tasks", "add_cancel " + lk);
        }

        public Dictionary<string, object> BuildStatePayload()
        {
            Dictionary<string, object> headerCopy;
            List<Dictionary<string, object>> itemsCopy;
            Dictionary<string, string> idmapCopy;
            string statusCopy;
            lock (_stateLock)
            {
                headerCopy = _header;
                itemsCopy = new List<Dictionary<string, object>>(_items);
                idmapCopy = new Dictionary<string, string>(_idmap);
                statusCopy = _lastStatus;
            }

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["header"] = headerCopy;
            payload["items"] = itemsCopy;
            payload["status"] = statusCopy;
            payload["idmap"] = idmapCopy;
            payload["showDone"] = _app.Config.tasks.showDone;
            return payload;
        }

        private static string SanitizeError(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return "";
            return Regex.Replace(msg, "(access_token|refresh_token|client_secret)\"?\\s*[:=]\\s*\"?[^\",&\\s]+", "$1=***");
        }

        private static string DictStr(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return "";
            return Convert.ToString(d[key]);
        }

        private static List<Dictionary<string, object>> ToDictList(object obj)
        {
            List<Dictionary<string, object>> res = new List<Dictionary<string, object>>();
            if (obj == null) return res;
            IEnumerable en = obj as IEnumerable;
            if (en == null || obj is string) return res;
            foreach (object el in en)
            {
                Dictionary<string, object> d = el as Dictionary<string, object>;
                if (d != null) res.Add(d);
            }
            return res;
        }

        private void SaveTokenEncrypted(Dictionary<string, object> tokObj)
        {
            string raw = _json.Serialize(tokObj);
            byte[] plain = Encoding.UTF8.GetBytes(raw);
            byte[] enc = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(_dataDir);
            File.WriteAllBytes(_tokenDatPath, enc);
            if (File.Exists(_tokenPath))
            {
                try { File.Delete(_tokenPath); } catch { }
            }
        }

        private bool HasAnyTasksAuth()
        {
            if (_app.Auth != null && _app.Auth.HasUnifiedToken) return true;
            return File.Exists(_credPath) && (File.Exists(_tokenDatPath) || File.Exists(_tokenPath));
        }

        private void EnsureAuthLoaded()
        {
            lock (_authLock)
            {
                if (_authLoaded) return;
                if (!File.Exists(_credPath)) throw new FileNotFoundException("credentials.json 없음");
                if (!File.Exists(_tokenDatPath) && !File.Exists(_tokenPath)) throw new FileNotFoundException("token.dat 없음");

                string credRaw = File.ReadAllText(_credPath, Encoding.UTF8);
                Dictionary<string, object> credObj = _json.Deserialize<Dictionary<string, object>>(credRaw);
                Dictionary<string, object> client = null;
                if (credObj != null)
                {
                    if (credObj.ContainsKey("installed")) client = credObj["installed"] as Dictionary<string, object>;
                    else if (credObj.ContainsKey("web")) client = credObj["web"] as Dictionary<string, object>;
                }
                if (client == null) throw new InvalidOperationException("credentials.json 형식 오류");

                _clientId = DictStr(client, "client_id");
                _clientSecret = DictStr(client, "client_secret");

                Dictionary<string, object> tokObj = null;
                if (File.Exists(_tokenDatPath))
                {
                    byte[] enc = File.ReadAllBytes(_tokenDatPath);
                    byte[] plain = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                    string tokRaw = Encoding.UTF8.GetString(plain);
                    tokObj = _json.Deserialize<Dictionary<string, object>>(tokRaw);
                    if (File.Exists(_tokenPath))
                    {
                        try { File.Delete(_tokenPath); } catch { }
                    }
                }
                else
                {
                    string tokRaw = File.ReadAllText(_tokenPath, Encoding.UTF8);
                    tokObj = _json.Deserialize<Dictionary<string, object>>(tokRaw);
                    if (tokObj != null)
                    {
                        SaveTokenEncrypted(tokObj);
                        _app.Log("tasks", "token_migrated_dpapi");
                    }
                }
                if (tokObj == null) throw new InvalidOperationException("token.dat 형식 오류");

                _accessToken = DictStr(tokObj, "access_token");
                _refreshToken = DictStr(tokObj, "refresh_token");
                string expStr = DictStr(tokObj, "expires_at");
                DateTimeOffset dto;
                if (DateTimeOffset.TryParse(expStr, out dto))
                {
                    _expiresAtUtc = dto.UtcDateTime;
                }
                _authLoaded = true;
            }
        }

        private string GetAccessToken()
        {
            if (_app.Auth != null && _app.Auth.HasUnifiedToken)
            {
                return _app.Auth.GetAccessToken();
            }
            lock (_authLock)
            {
                EnsureAuthLoaded();
                if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow.AddMinutes(2) < _expiresAtUtc)
                {
                    return _accessToken;
                }

                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                string body = "client_id=" + Uri.EscapeDataString(_clientId)
                    + "&client_secret=" + Uri.EscapeDataString(_clientSecret)
                    + "&refresh_token=" + Uri.EscapeDataString(_refreshToken)
                    + "&grant_type=refresh_token";
                byte[] bytes = Encoding.UTF8.GetBytes(body);

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://oauth2.googleapis.com/token");
                req.Method = "POST";
                req.ContentType = "application/x-www-form-urlencoded";
                req.ContentLength = bytes.Length;
                req.Timeout = 15000;
                req.ReadWriteTimeout = 15000;
                using (Stream st = req.GetRequestStream())
                {
                    st.Write(bytes, 0, bodyBytesLength(bytes));
                }

                string respText = "";
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream rs = resp.GetResponseStream())
                {
                    if (rs != null)
                    {
                        using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                        {
                            respText = sr.ReadToEnd();
                        }
                    }
                }

                Dictionary<string, object> r = _json.Deserialize<Dictionary<string, object>>(respText);
                _accessToken = DictStr(r, "access_token");
                string newRefresh = DictStr(r, "refresh_token");
                if (!string.IsNullOrEmpty(newRefresh)) _refreshToken = newRefresh;
                int expiresIn = 3500;
                if (r != null && r.ContainsKey("expires_in"))
                {
                    try { expiresIn = Convert.ToInt32(r["expires_in"]); } catch { }
                }
                _expiresAtUtc = DateTime.UtcNow.AddSeconds(expiresIn);

                Dictionary<string, object> save = new Dictionary<string, object>();
                save["refresh_token"] = _refreshToken;
                save["access_token"] = _accessToken;
                save["token_type"] = "Bearer";
                save["expires_at"] = DateTime.Now.AddSeconds(expiresIn).ToString("o");
                SaveTokenEncrypted(save);

                return _accessToken;
            }
        }

        private static int bodyBytesLength(byte[] b)
        {
            return b.Length;
        }

        private static string ApiRequest(string method, string uri, string token, string jsonBody)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(uri);
            req.Method = method;
            req.Headers.Add("Authorization", "Bearer " + token);
            req.Accept = "application/json";
            req.Timeout = 20000;
            req.ReadWriteTimeout = 20000;

            if (jsonBody != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.ContentType = "application/json; charset=utf-8";
                req.ContentLength = bytes.Length;
                using (Stream st = req.GetRequestStream())
                {
                    st.Write(bytes, 0, bytes.Length);
                }
            }
            else if (method == "POST")
            {
                req.ContentLength = 0;
            }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            {
                if (rs == null) return "";
                using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        private static string FormatDoneWhenKst(DateTimeOffset dt)
        {
            DateTimeOffset kst = dt.ToOffset(TimeSpan.FromHours(9));
            string[] week = new string[] { "일", "월", "화", "수", "목", "금", "토" };
            return "완료일: " + kst.Month + "월 " + kst.Day + "일 (" + week[(int)kst.DayOfWeek] + ")";
        }

        private void FetchFromGoogle()
        {
            string token = GetAccessToken();
            string listsRaw = ApiRequest("GET", "https://tasks.googleapis.com/tasks/v1/users/@me/lists", token, null);
            Dictionary<string, object> listsObj = _json.Deserialize<Dictionary<string, object>>(listsRaw);
            List<Dictionary<string, object>> lists = ToDictList(listsObj != null && listsObj.ContainsKey("items") ? listsObj["items"] : null);
            if (lists.Count == 0)
            {
                lock (_stateLock)
                {
                    _header = new Dictionary<string, object>();
                    _header["ListTitle"] = "할 일 목록";
                    _header["ListId"] = "";
                    _header["ListIndex"] = "0";
                    _header["ListCount"] = "0";
                    _header["lists"] = new List<Dictionary<string, object>>();
                    _items = new List<Dictionary<string, object>>();
                }
                SaveCache();
                return;
            }

            int idx = _app.Config.tasks.listIndex;
            if (idx < 0 || idx >= lists.Count)
            {
                idx = 0;
                _app.Config.tasks.listIndex = 0;
            }
            Dictionary<string, object> current = lists[idx];
            string listId = DictStr(current, "id");
            string listTitle = DictStr(current, "title");

            List<Dictionary<string, object>> rawTasks = new List<Dictionary<string, object>>();
            string pageToken = "";
            do
            {
                string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks?showCompleted=true&showHidden=true&maxResults=100";
                if (!string.IsNullOrEmpty(pageToken)) uri += "&pageToken=" + Uri.EscapeDataString(pageToken);
                string pageRaw = ApiRequest("GET", uri, token, null);
                Dictionary<string, object> pageObj = _json.Deserialize<Dictionary<string, object>>(pageRaw);
                if (pageObj != null && pageObj.ContainsKey("items"))
                {
                    List<Dictionary<string, object>> batch = ToDictList(pageObj["items"]);
                    for (int i = 0; i < batch.Count; i++)
                    {
                        Dictionary<string, object> t = batch[i];
                        bool del = false;
                        if (t.ContainsKey("deleted") && t["deleted"] is bool) del = (bool)t["deleted"];
                        if (!del) rawTasks.Add(t);
                    }
                }
                pageToken = DictStr(pageObj, "nextPageToken");
            } while (!string.IsNullOrEmpty(pageToken));

            List<Dictionary<string, object>> openRaw = new List<Dictionary<string, object>>();
            List<Dictionary<string, object>> doneRaw = new List<Dictionary<string, object>>();
            for (int i = 0; i < rawTasks.Count; i++)
            {
                Dictionary<string, object> t = rawTasks[i];
                if (DictStr(t, "status") == "completed") doneRaw.Add(t);
                else openRaw.Add(t);
            }

            openRaw.Sort(delegate(Dictionary<string, object> a, Dictionary<string, object> b)
            {
                return string.Compare(DictStr(a, "position"), DictStr(b, "position"), StringComparison.Ordinal);
            });
            doneRaw.Sort(delegate(Dictionary<string, object> a, Dictionary<string, object> b)
            {
                DateTimeOffset da = DateTimeOffset.MinValue;
                DateTimeOffset db = DateTimeOffset.MinValue;
                DateTimeOffset.TryParse(DictStr(a, "completed"), out da);
                DateTimeOffset.TryParse(DictStr(b, "completed"), out db);
                return db.CompareTo(da);
            });

            DateTime today = DateTime.Now.Date;
            List<Dictionary<string, object>> formatted = new List<Dictionary<string, object>>();
            int order = 1;

            for (int pass = 0; pass < 2; pass++)
            {
                bool isDone = (pass == 1);
                List<Dictionary<string, object>> src = isDone ? doneRaw : openRaw;
                for (int i = 0; i < src.Count; i++)
                {
                    Dictionary<string, object> t = src[i];
                    string id = DictStr(t, "id");
                    if (string.IsNullOrEmpty(id)) continue;

                    string dueText = "";
                    string dueIso = "";
                    bool overdue = false;
                    string dueStr = DictStr(t, "due");
                    if (!string.IsNullOrEmpty(dueStr))
                    {
                        DateTimeOffset dto;
                        if (DateTimeOffset.TryParse(dueStr, out dto))
                        {
                            DateTime dd = dto.UtcDateTime.Date;
                            dueIso = dd.ToString("yyyy-MM-dd");
                            dueText = dd.Month + "월 " + dd.Day + "일";
                            if (dd.Year != today.Year) dueText = dd.Year + "년 " + dueText;
                            if (!isDone && dd < today) overdue = true;
                        }
                    }

                    string doneWhen = "";
                    string doneIso = "";
                    if (isDone)
                    {
                        string compStr = DictStr(t, "completed");
                        DateTimeOffset cto;
                        if (!string.IsNullOrEmpty(compStr) && DateTimeOffset.TryParse(compStr, out cto))
                        {
                            doneIso = cto.ToOffset(TimeSpan.FromHours(9)).ToString("yyyy-MM-dd");
                            doneWhen = FormatDoneWhenKst(cto);
                        }
                    }

                    Dictionary<string, object> row = new Dictionary<string, object>();
                    row["id"] = id;
                    row["title"] = DictStr(t, "title");
                    row["notes"] = DictStr(t, "notes");
                    row["due"] = dueText;
                    row["dueIso"] = dueIso;
                    row["overdue"] = overdue;
                    row["done"] = isDone;
                    row["doneWhen"] = doneWhen;
                    row["doneIso"] = doneIso;
                    row["order"] = order++;
                    formatted.Add(row);
                }
            }

            List<Dictionary<string, object>> listMeta = new List<Dictionary<string, object>>();
            for (int i = 0; i < lists.Count; i++)
            {
                Dictionary<string, object> entry = new Dictionary<string, object>();
                entry["index"] = i;
                entry["name"] = DictStr(lists[i], "title");
                listMeta.Add(entry);
            }

            Dictionary<string, object> hdr = new Dictionary<string, object>();
            hdr["ListTitle"] = listTitle;
            hdr["ListId"] = listId;
            hdr["ListIndex"] = idx.ToString();
            hdr["ListCount"] = lists.Count.ToString();
            hdr["OpenCount"] = openRaw.Count.ToString();
            hdr["DoneCount"] = doneRaw.Count.ToString();
            hdr["Count"] = (openRaw.Count + doneRaw.Count).ToString();
            hdr["lists"] = listMeta;

            lock (_stateLock)
            {
                _header = hdr;
                _items = formatted;
            }
            SaveCache();
            _app.Log("tasks", "fetch_ok list=" + listTitle + " open=" + openRaw.Count + " done=" + doneRaw.Count);
        }

        private string GetListId()
        {
            lock (_stateLock)
            {
                return DictStr(_header, "ListId");
            }
        }

        private bool IsKnownTask(string taskId)
        {
            if (string.IsNullOrEmpty(taskId)) return false;
            lock (_stateLock)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (DictStr(_items[i], "id") == taskId) return true;
                }
            }
            return false;
        }

        private string ResolveTaskId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (!id.StartsWith("local:", StringComparison.Ordinal)) return id;
            lock (_stateLock)
            {
                if (_idmap.ContainsKey(id) && !string.IsNullOrEmpty(_idmap[id]) && _idmap[id] != "-")
                    return _idmap[id];
            }
            return "";
        }

        private void ApplyLocalToggle(string taskId, bool done)
        {
            lock (_stateLock)
            {
                Dictionary<string, object> hit = null;
                List<Dictionary<string, object>> open = new List<Dictionary<string, object>>();
                List<Dictionary<string, object>> closed = new List<Dictionary<string, object>>();
                for (int i = 0; i < _items.Count; i++)
                {
                    Dictionary<string, object> it = _items[i];
                    if (DictStr(it, "id") == taskId)
                    {
                        hit = it;
                    }
                    else
                    {
                        bool isD = it.ContainsKey("done") && it["done"] is bool && (bool)it["done"];
                        if (isD) closed.Add(it);
                        else open.Add(it);
                    }
                }
                if (hit == null) return;
                hit["done"] = done;
                if (done)
                {
                    hit["overdue"] = false;
                    hit["doneWhen"] = FormatDoneWhenKst(DateTimeOffset.UtcNow);
                    closed.Insert(0, hit);
                }
                else
                {
                    hit["doneWhen"] = "";
                    open.Insert(0, hit);
                }
                List<Dictionary<string, object>> merged = new List<Dictionary<string, object>>();
                int order = 1;
                for (int i = 0; i < open.Count; i++) { open[i]["order"] = order++; merged.Add(open[i]); }
                for (int i = 0; i < closed.Count; i++) { closed[i]["order"] = order++; merged.Add(closed[i]); }
                _items = merged;
                _header["OpenCount"] = open.Count.ToString();
                _header["DoneCount"] = closed.Count.ToString();
                _header["Count"] = merged.Count.ToString();
            }
            SaveCache();
        }

        private void ApplyLocalRemove(string taskId)
        {
            lock (_stateLock)
            {
                List<Dictionary<string, object>> keep = new List<Dictionary<string, object>>();
                int openC = 0, doneC = 0, order = 1;
                for (int i = 0; i < _items.Count; i++)
                {
                    Dictionary<string, object> it = _items[i];
                    if (DictStr(it, "id") == taskId) continue;
                    it["order"] = order++;
                    keep.Add(it);
                    bool isD = it.ContainsKey("done") && it["done"] is bool && (bool)it["done"];
                    if (isD) doneC++; else openC++;
                }
                _items = keep;
                _header["OpenCount"] = openC.ToString();
                _header["DoneCount"] = doneC.ToString();
                _header["Count"] = keep.Count.ToString();
            }
            SaveCache();
        }

        private void ApplyLocalClearDone()
        {
            lock (_stateLock)
            {
                List<Dictionary<string, object>> keep = new List<Dictionary<string, object>>();
                int order = 1;
                for (int i = 0; i < _items.Count; i++)
                {
                    Dictionary<string, object> it = _items[i];
                    bool isD = it.ContainsKey("done") && it["done"] is bool && (bool)it["done"];
                    if (isD) continue;
                    it["order"] = order++;
                    keep.Add(it);
                }
                _items = keep;
                _header["OpenCount"] = keep.Count.ToString();
                _header["DoneCount"] = "0";
                _header["Count"] = keep.Count.ToString();
            }
            SaveCache();
        }

        private void ApplyLocalRename(string taskId, string title)
        {
            lock (_stateLock)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (DictStr(_items[i], "id") == taskId)
                    {
                        _items[i]["title"] = title;
                        break;
                    }
                }
            }
            SaveCache();
        }

        private void WorkerLoop()
        {
            while (!_stopping)
            {
                string payload = null;
                lock (_queueLock)
                {
                    if (_opQueue.Count > 0)
                    {
                        payload = _opQueue.Dequeue();
                        _opBusy = true;
                    }
                    else
                    {
                        _opBusy = false;
                    }
                }
                if (payload == null)
                {
                    _opSignal.WaitOne(1000);
                    continue;
                }

                try
                {
                    ProcessOp(payload.Trim());
                }
                catch (Exception ex)
                {
                    _app.Log("tasks", "error op_loop: " + SanitizeError(ex.Message));
                }
                finally
                {
                    lock (_queueLock)
                    {
                        _opBusy = (_opQueue.Count > 0);
                    }
                }
            }
        }

        private void ProcessOp(string payload)
        {
            string[] parts = payload.Split(new char[] { '|' }, 4);
            if (parts.Length == 0) return;
            string cmd = parts[0];

            try
            {
                if (cmd == "refresh")
                {
                    if (!HasAnyTasksAuth()) return;
                    FetchFromGoogle();
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                    return;
                }
                if (cmd == "list" && parts.Length >= 2)
                {
                    int newIdx;
                    if (int.TryParse(parts[1], out newIdx))
                    {
                        _app.Config.tasks.listIndex = newIdx;
                        _app.SaveConfig();
                        FetchFromGoogle();
                        SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                    }
                    return;
                }

                string listId = GetListId();
                if (string.IsNullOrEmpty(listId))
                {
                    FetchFromGoogle();
                    listId = GetListId();
                    if (string.IsNullOrEmpty(listId))
                    {
                        SetStatusAndPush("fail|refresh|");
                        return;
                    }
                }

                string token = GetAccessToken();

                if (cmd == "toggle" && parts.Length >= 3)
                {
                    string taskId = ResolveTaskId(parts[1]);
                    if (!IsKnownTask(taskId))
                    {
                        _app.Log("tasks", "skip toggle missing " + parts[1]);
                        return;
                    }
                    bool done = (parts[2] == "1");
                    string genSuffix = (parts.Length >= 4 && Regex.IsMatch(parts[3], @"^\d+$")) ? ("|" + parts[3]) : "";
                    Dictionary<string, object> bodyObj = new Dictionary<string, object>();
                    bodyObj["status"] = done ? "completed" : "needsAction";
                    string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks/" + Uri.EscapeDataString(taskId);
                    ApiRequest("PATCH", uri, token, _json.Serialize(bodyObj));
                    ApplyLocalToggle(taskId, done);
                    _app.Log("tasks", "toggle_ok " + taskId + " done=" + done);
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks + genSuffix);
                }
                else if (cmd == "delete" && parts.Length >= 2)
                {
                    string taskId = ResolveTaskId(parts[1]);
                    if (!IsKnownTask(taskId))
                    {
                        _app.Log("tasks", "skip delete missing " + parts[1]);
                        return;
                    }
                    string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks/" + Uri.EscapeDataString(taskId);
                    try
                    {
                        ApiRequest("DELETE", uri, token, null);
                    }
                    catch (WebException wex)
                    {
                        HttpWebResponse hr = wex.Response as HttpWebResponse;
                        if (hr == null || (hr.StatusCode != HttpStatusCode.NotFound && hr.StatusCode != HttpStatusCode.Gone))
                            throw;
                    }
                    ApplyLocalRemove(taskId);
                    _app.Log("tasks", "delete_ok " + taskId);
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                }
                else if (cmd == "clear")
                {
                    List<string> doneIds = new List<string>();
                    lock (_stateLock)
                    {
                        for (int i = 0; i < _items.Count; i++)
                        {
                            Dictionary<string, object> it = _items[i];
                            bool isD = it.ContainsKey("done") && it["done"] is bool && (bool)it["done"];
                            if (isD)
                            {
                                string id = DictStr(it, "id");
                                if (!string.IsNullOrEmpty(id)) doneIds.Add(id);
                            }
                        }
                    }
                    for (int i = 0; i < doneIds.Count; i++)
                    {
                        string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks/" + Uri.EscapeDataString(doneIds[i]);
                        try
                        {
                            ApiRequest("DELETE", uri, token, null);
                        }
                        catch (WebException wex)
                        {
                            HttpWebResponse hr = wex.Response as HttpWebResponse;
                            if (hr == null || (hr.StatusCode != HttpStatusCode.NotFound && hr.StatusCode != HttpStatusCode.Gone))
                                throw;
                        }
                    }
                    ApplyLocalClearDone();
                    _app.Log("tasks", "clear_ok count=" + doneIds.Count);
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                }
                else if (cmd == "adddue" && parts.Length >= 4)
                {
                    string localId = parts[1].Trim();
                    string dueIso = parts[2].Trim();
                    string title = parts[3];
                    if (string.IsNullOrWhiteSpace(title)) return;

                    if (!string.IsNullOrEmpty(localId))
                    {
                        lock (_stateLock)
                        {
                            if (_idmap.ContainsKey(localId))
                            {
                                _app.Log("tasks", "skip dup adddue " + localId);
                                return;
                            }
                            if (_cancelledLocalKeys.Contains(localId))
                            {
                                _cancelledLocalKeys.Remove(localId);
                                _idmap[localId] = "-";
                                _app.Log("tasks", "cancel adddue " + localId);
                                SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                                return;
                            }
                        }
                    }

                    Dictionary<string, object> bodyObj = new Dictionary<string, object>();
                    bodyObj["title"] = title;
                    if (Regex.IsMatch(dueIso, @"^\d{4}-\d{2}-\d{2}$"))
                    {
                        bodyObj["due"] = dueIso + "T00:00:00.000Z";
                    }
                    string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks";
                    string createdRaw = ApiRequest("POST", uri, token, _json.Serialize(bodyObj));
                    Dictionary<string, object> created = _json.Deserialize<Dictionary<string, object>>(createdRaw);
                    string newId = DictStr(created, "id");
                    if (!string.IsNullOrEmpty(localId) && !string.IsNullOrEmpty(newId))
                    {
                        lock (_stateLock)
                        {
                            _idmap[localId] = newId;
                        }
                        _app.Log("tasks", "adddue_ok " + localId + " -> " + newId + " due=" + dueIso);
                    }
                    else
                    {
                        _app.Log("tasks", "adddue_ok " + newId + " due=" + dueIso);
                    }
                    FetchFromGoogle();
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                }
                else if (cmd == "add" && parts.Length >= 2)
                {
                    string localId = "";
                    string prevLocal = "";
                    string title = parts[1];
                    Match mLocal = Regex.Match(parts[1], @"^(local:-?\d+)(>(local:-?\d+))?$");
                    if (parts.Length >= 3 && mLocal.Success)
                    {
                        localId = mLocal.Groups[1].Value;
                        prevLocal = mLocal.Groups[3].Value;
                        title = parts[2];
                        if (parts.Length >= 4 && !string.IsNullOrEmpty(parts[3]))
                            title = title + "|" + parts[3];
                    }
                    if (string.IsNullOrWhiteSpace(title)) return;

                    if (!string.IsNullOrEmpty(localId))
                    {
                        lock (_stateLock)
                        {
                            if (_idmap.ContainsKey(localId))
                            {
                                _app.Log("tasks", "skip dup add " + localId);
                                return;
                            }
                            if (_cancelledLocalKeys.Contains(localId))
                            {
                                _cancelledLocalKeys.Remove(localId);
                                _idmap[localId] = "-";
                                _app.Log("tasks", "cancel add " + localId);
                                SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                                return;
                            }
                        }
                    }

                    Dictionary<string, object> bodyObj = new Dictionary<string, object>();
                    bodyObj["title"] = title;
                    string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks";
                    if (!string.IsNullOrEmpty(prevLocal))
                    {
                        string prevServer = ResolveTaskId(prevLocal);
                        if (!string.IsNullOrEmpty(prevServer))
                            uri += "?previous=" + Uri.EscapeDataString(prevServer);
                    }
                    string createdRaw = ApiRequest("POST", uri, token, _json.Serialize(bodyObj));
                    Dictionary<string, object> created = _json.Deserialize<Dictionary<string, object>>(createdRaw);
                    string newId = DictStr(created, "id");
                    if (!string.IsNullOrEmpty(localId) && !string.IsNullOrEmpty(newId))
                    {
                        lock (_stateLock)
                        {
                            _idmap[localId] = newId;
                        }
                        _app.Log("tasks", "add_ok " + localId + " -> " + newId);
                    }
                    else
                    {
                        _app.Log("tasks", "add_ok " + newId);
                    }
                    FetchFromGoogle();
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                }
                else if (cmd == "rename" && parts.Length >= 3)
                {
                    string taskId = ResolveTaskId(parts[1]);
                    string title = parts[2];
                    if (parts.Length >= 4 && !string.IsNullOrEmpty(parts[3]))
                        title = title + "|" + parts[3];
                    if (string.IsNullOrWhiteSpace(title) || !IsKnownTask(taskId))
                    {
                        _app.Log("tasks", "skip rename missing " + parts[1]);
                        return;
                    }
                    Dictionary<string, object> bodyObj = new Dictionary<string, object>();
                    bodyObj["title"] = title;
                    string uri = "https://tasks.googleapis.com/tasks/v1/lists/" + Uri.EscapeDataString(listId) + "/tasks/" + Uri.EscapeDataString(taskId);
                    ApiRequest("PATCH", uri, token, _json.Serialize(bodyObj));
                    ApplyLocalRename(taskId, title);
                    _app.Log("tasks", "rename_ok " + taskId);
                    SetStatusAndPush("apply|" + DateTime.UtcNow.Ticks);
                }
            }
            catch (Exception ex)
            {
                _app.Log("tasks", "error op=" + cmd + " " + SanitizeError(ex.Message));
                if (cmd == "toggle" && parts.Length >= 3)
                {
                    string back = (parts[2] == "1") ? "0" : "1";
                    SetStatusAndPush("fail|" + parts[1] + "|" + back);
                }
                else if (cmd == "delete" && parts.Length >= 2)
                {
                    SetStatusAndPush("fail|del|" + parts[1]);
                }
                else if (cmd == "clear")
                {
                    SetStatusAndPush("fail|clear|");
                }
                else if (cmd == "refresh")
                {
                    SetStatusAndPush("fail|refresh|");
                }
                else if (cmd == "list")
                {
                    SetStatusAndPush("fail|list|");
                }
                else
                {
                    SetStatusAndPush("fail|add|");
                }
            }
        }

        private void SetStatusAndPush(string status)
        {
            lock (_stateLock)
            {
                _lastStatus = status;
            }
            if (_onStateChanged != null)
            {
                try { _onStateChanged(BuildStatePayload()); } catch { }
            }
        }

        private void LoadCache()
        {
            try
            {
                if (!File.Exists(_cachePath)) return;
                string raw = File.ReadAllText(_cachePath, Encoding.UTF8);
                Dictionary<string, object> obj = _json.Deserialize<Dictionary<string, object>>(raw);
                if (obj == null) return;
                lock (_stateLock)
                {
                    if (obj.ContainsKey("header") && obj["header"] is Dictionary<string, object>)
                        _header = (Dictionary<string, object>)obj["header"];
                    if (obj.ContainsKey("items"))
                        _items = ToDictList(obj["items"]);
                }
            }
            catch { }
        }

        private void SaveCache()
        {
            try
            {
                Dictionary<string, object> snap = new Dictionary<string, object>();
                lock (_stateLock)
                {
                    snap["header"] = _header;
                    snap["items"] = _items;
                }
                File.WriteAllText(_cachePath, _json.Serialize(snap), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
