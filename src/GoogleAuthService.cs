using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace GoogleCalendarWidget
{
    public class GoogleAuthService
    {
        private const string SCOPES = "https://www.googleapis.com/auth/calendar https://www.googleapis.com/auth/tasks";
        private readonly GoogleCalendarApp _app;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly object _authLock = new object();
        private readonly object _loginLock = new object();

        private readonly string _clientPath;
        private readonly string _tokenPath;
        private readonly string _legacyCalClientPath;
        private readonly string _legacyCalTokenPath;
        private readonly string _legacyTasksClientPath;
        private readonly string _legacyTasksTokenPath;
        private readonly string _legacyTasksTokenDatPath;

        private string _accessToken = "";
        private DateTime _accessExpiresUtc = DateTime.MinValue;

        private TcpListener _activeListener;
        private volatile bool _loginCancelled = false;
        private volatile bool _loginInProgress = false;

        public GoogleAuthService(GoogleCalendarApp app)
        {
            _app = app;
            _clientPath = Path.Combine(app.DataDir, "oauth_client.json");
            _tokenPath = Path.Combine(app.DataDir, "oauth_token.dat");
            _legacyCalClientPath = Path.Combine(app.DataDir, "calendar", "client_secret.json");
            _legacyCalTokenPath = Path.Combine(app.DataDir, "calendar", "token.dat");
            _legacyTasksClientPath = Path.Combine(app.DataDir, "tasks", "credentials.json");
            _legacyTasksTokenPath = Path.Combine(app.DataDir, "tasks", "token.json");
            _legacyTasksTokenDatPath = Path.Combine(app.DataDir, "tasks", "token.dat");
        }

        public bool HasUnifiedToken
        {
            get
            {
                try { return File.Exists(_tokenPath) && new FileInfo(_tokenPath).Length > 10; }
                catch { return false; }
            }
        }

        public bool HasLegacyToken
        {
            get
            {
                try { return File.Exists(_legacyCalTokenPath) || File.Exists(_legacyTasksTokenDatPath) || File.Exists(_legacyTasksTokenPath); }
                catch { return false; }
            }
        }

        public bool HasClientJson
        {
            get { return !string.IsNullOrEmpty(ResolveClientPath()); }
        }

        public bool LoginInProgress
        {
            get { return _loginInProgress; }
        }

        private string ResolveClientPath()
        {
            if (File.Exists(_clientPath)) return _clientPath;
            if (File.Exists(_legacyCalClientPath)) return _legacyCalClientPath;
            if (File.Exists(_legacyTasksClientPath)) return _legacyTasksClientPath;
            return "";
        }

        private string ResolveClientLabel(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            if (string.Equals(path, _clientPath, StringComparison.OrdinalIgnoreCase)) return "oauth_client.json";
            if (string.Equals(path, _legacyCalClientPath, StringComparison.OrdinalIgnoreCase)) return "calendar/client_secret.json";
            if (string.Equals(path, _legacyTasksClientPath, StringComparison.OrdinalIgnoreCase)) return "tasks/credentials.json";
            return Path.GetFileName(path);
        }

        public Dictionary<string, object> GetStatusPayload()
        {
            string cp = ResolveClientPath();
            bool hasUnified = HasUnifiedToken;
            bool hasLegacy = HasLegacyToken;
            string mode = hasUnified ? "unified" : (hasLegacy ? "legacy" : "none");

            Dictionary<string, object> d = new Dictionary<string, object>();
            d["authenticated"] = hasUnified || hasLegacy;
            d["mode"] = mode;
            d["hasClient"] = !string.IsNullOrEmpty(cp);
            d["clientSource"] = ResolveClientLabel(cp);
            d["loginInProgress"] = _loginInProgress;
            return d;
        }

        private static string SanitizeError(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return "";
            return Regex.Replace(msg, "(access_token|refresh_token|client_secret|code_verifier|code)\"?\\s*[:=]\\s*\"?[^\",&\\s]+", "$1=***");
        }

        private static string DictStr(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return "";
            return Convert.ToString(d[key]);
        }

        private bool ParseClientJson(string raw, out string clientId, out string clientSecret, out string err)
        {
            clientId = "";
            clientSecret = "";
            err = "";
            try
            {
                Dictionary<string, object> obj = _json.Deserialize<Dictionary<string, object>>(raw);
                Dictionary<string, object> c = null;
                if (obj != null)
                {
                    if (obj.ContainsKey("installed")) c = obj["installed"] as Dictionary<string, object>;
                    else if (obj.ContainsKey("web")) c = obj["web"] as Dictionary<string, object>;
                }
                if (c == null)
                {
                    err = "invalid_format";
                    return false;
                }
                clientId = DictStr(c, "client_id").Trim();
                clientSecret = DictStr(c, "client_secret").Trim();
                if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
                {
                    err = "missing_fields";
                    return false;
                }
                return true;
            }
            catch
            {
                err = "parse_error";
                return false;
            }
        }

        public bool ImportClientJson(string sourceFilePath, out string errorMsg)
        {
            errorMsg = "";
            try
            {
                if (string.IsNullOrEmpty(sourceFilePath) || !File.Exists(sourceFilePath))
                {
                    errorMsg = "file_not_found";
                    return false;
                }
                string raw = File.ReadAllText(sourceFilePath, Encoding.UTF8);
                string cid;
                string csec;
                string parseErr;
                if (!ParseClientJson(raw, out cid, out csec, out parseErr))
                {
                    errorMsg = parseErr;
                    return false;
                }
                Directory.CreateDirectory(_app.DataDir);
                File.WriteAllText(_clientPath, raw, new UTF8Encoding(false));
                _app.Log("auth", "client_imported");
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = SanitizeError(ex.Message);
                _app.Log("auth", "error client_import: " + errorMsg);
                return false;
            }
        }

        private void SaveTokenEncrypted(string refreshToken, string accessToken, int expiresInSec, string scope)
        {
            Dictionary<string, object> tok = new Dictionary<string, object>();
            tok["refresh_token"] = refreshToken;
            tok["access_token"] = accessToken;
            tok["expires_at_utc"] = DateTime.UtcNow.AddSeconds(expiresInSec).ToString("o");
            tok["scope"] = scope ?? SCOPES;

            string raw = _json.Serialize(tok);
            byte[] plain = Encoding.UTF8.GetBytes(raw);
            byte[] enc = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(_app.DataDir);
            File.WriteAllBytes(_tokenPath, enc);

            _accessToken = accessToken;
            _accessExpiresUtc = DateTime.UtcNow.AddSeconds(expiresInSec);
        }

        private Dictionary<string, object> LoadTokenEncrypted()
        {
            byte[] enc = File.ReadAllBytes(_tokenPath);
            byte[] plain = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
            string raw = Encoding.UTF8.GetString(plain);
            return _json.Deserialize<Dictionary<string, object>>(raw);
        }

        private string PostForm(string url, string formBody)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            byte[] bytes = Encoding.UTF8.GetBytes(formBody);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded";
            req.ContentLength = bytes.Length;
            req.Timeout = 15000;
            req.ReadWriteTimeout = 15000;
            using (Stream st = req.GetRequestStream())
            {
                st.Write(bytes, 0, bytes.Length);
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

        public string GetAccessToken()
        {
            lock (_authLock)
            {
                if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow.AddMinutes(2) < _accessExpiresUtc)
                {
                    return _accessToken;
                }
                if (!HasUnifiedToken) throw new FileNotFoundException("oauth_token_missing");

                string cp = ResolveClientPath();
                if (string.IsNullOrEmpty(cp)) throw new FileNotFoundException("oauth_client_missing");

                string cid;
                string csec;
                string perr;
                if (!ParseClientJson(File.ReadAllText(cp, Encoding.UTF8), out cid, out csec, out perr))
                {
                    throw new InvalidOperationException("oauth_client_invalid");
                }

                Dictionary<string, object> stored = LoadTokenEncrypted();
                if (stored == null) throw new InvalidOperationException("oauth_token_invalid");

                string cachedAccess = DictStr(stored, "access_token");
                string expStr = DictStr(stored, "expires_at_utc");
                DateTimeOffset dto;
                if (!string.IsNullOrEmpty(cachedAccess) && DateTimeOffset.TryParse(expStr, out dto))
                {
                    if (DateTime.UtcNow.AddMinutes(2) < dto.UtcDateTime)
                    {
                        _accessToken = cachedAccess;
                        _accessExpiresUtc = dto.UtcDateTime;
                        return _accessToken;
                    }
                }

                string refreshToken = DictStr(stored, "refresh_token");
                if (string.IsNullOrEmpty(refreshToken)) throw new InvalidOperationException("oauth_refresh_missing");

                string body = "client_id=" + Uri.EscapeDataString(cid)
                    + "&client_secret=" + Uri.EscapeDataString(csec)
                    + "&refresh_token=" + Uri.EscapeDataString(refreshToken)
                    + "&grant_type=refresh_token";

                string respText = PostForm("https://oauth2.googleapis.com/token", body);
                Dictionary<string, object> r = _json.Deserialize<Dictionary<string, object>>(respText);
                string newAccess = DictStr(r, "access_token");
                if (string.IsNullOrEmpty(newAccess)) throw new InvalidOperationException("oauth_refresh_empty");

                string newRefresh = DictStr(r, "refresh_token");
                if (string.IsNullOrEmpty(newRefresh)) newRefresh = refreshToken;
                int expiresIn = 3500;
                if (r != null && r.ContainsKey("expires_in"))
                {
                    try { expiresIn = Convert.ToInt32(r["expires_in"]); } catch { }
                }
                string scope = DictStr(r, "scope");
                if (string.IsNullOrEmpty(scope)) scope = DictStr(stored, "scope");

                SaveTokenEncrypted(newRefresh, newAccess, expiresIn, scope);
                return _accessToken;
            }
        }

        private static string Base64UrlEncode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private static string RandomBase64Url(int byteLen)
        {
            byte[] buf = new byte[byteLen];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buf);
            }
            return Base64UrlEncode(buf);
        }

        private static string ComputeCodeChallengeS256(string verifier)
        {
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
            {
                hash = sha.ComputeHash(Encoding.ASCII.GetBytes(verifier));
            }
            return Base64UrlEncode(hash);
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return d;
            string q = query.StartsWith("?") ? query.Substring(1) : query;
            string[] parts = q.Split('&');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                if (string.IsNullOrEmpty(p)) continue;
                int eq = p.IndexOf('=');
                if (eq < 0)
                {
                    d[Uri.UnescapeDataString(p.Replace('+', ' '))] = "";
                }
                else
                {
                    string k = Uri.UnescapeDataString(p.Substring(0, eq).Replace('+', ' '));
                    string v = Uri.UnescapeDataString(p.Substring(eq + 1).Replace('+', ' '));
                    d[k] = v;
                }
            }
            return d;
        }

        private static void WriteHttpHtml(NetworkStream stream, int statusCode, string statusText, string html)
        {
            byte[] body = Encoding.UTF8.GetBytes(html);
            string headers = "HTTP/1.1 " + statusCode + " " + statusText + "\r\n"
                + "Content-Type: text/html; charset=utf-8\r\n"
                + "Content-Length: " + body.Length + "\r\n"
                + "Connection: close\r\n\r\n";
            byte[] hBytes = Encoding.ASCII.GetBytes(headers);
            stream.Write(hBytes, 0, hBytes.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private static string BuildCallbackHtml(bool ok, bool isEn, string detail)
        {
            string title = ok
                ? (isEn ? "Google Account Connected" : "Google 계정 연결 완료")
                : (isEn ? "Connection Failed" : "계정 연결 실패");
            string sub = ok
                ? (isEn ? "Calendar &amp; Tasks are now linked with a single unified login. You can close this tab and return to the widget." : "캘린더와 할 일이 단일 통합 OAuth로 연결되었습니다. 이 창을 닫고 위젯으로 돌아가세요.")
                : WebUtility.HtmlEncode(detail ?? (isEn ? "Please try again from the widget." : "위젯에서 다시 시도해 주세요."));
            string badgeBg = ok ? "#E6F4EA" : "#FCE8E6";
            string badgeFg = ok ? "#137333" : "#B3261E";
            string icon = ok ? "&#10003;" : "!";
            return "<!DOCTYPE html><html><head><meta charset='utf-8'/><title>" + title + "</title>"
                + "<style>body{margin:0;height:100vh;display:flex;align-items:center;justify-content:center;background:#F8FAFD;font-family:'Segoe UI','Malgun Gothic',sans-serif;color:#1F1F1F}"
                + ".card{background:#FFF;border:1px solid #DDE3EA;border-radius:20px;padding:36px 40px;max-width:420px;text-align:center;box-shadow:0 6px 24px rgba(0,0,0,.08)}"
                + ".badge{width:52px;height:52px;border-radius:50%;margin:0 auto 18px;display:flex;align-items:center;justify-content:center;background:" + badgeBg + ";color:" + badgeFg + ";font-size:26px;font-weight:700}"
                + "h1{margin:0 0 10px;font-size:20px;font-weight:600}p{margin:0;font-size:14px;line-height:1.55;color:#444746}</style></head>"
                + "<body><div class='card'><div class='badge'>" + icon + "</div><h1>" + title + "</h1><p>" + sub + "</p></div></body></html>";
        }

        public void CancelLogin()
        {
            _loginCancelled = true;
            lock (_loginLock)
            {
                if (_activeListener != null)
                {
                    try { _activeListener.Stop(); } catch { }
                    _activeListener = null;
                }
            }
        }

        public void Disconnect()
        {
            lock (_authLock)
            {
                _accessToken = "";
                _accessExpiresUtc = DateTime.MinValue;
                try
                {
                    if (File.Exists(_tokenPath)) File.Delete(_tokenPath);
                }
                catch { }
            }
            _app.Log("auth", "disconnected");
        }

        public void StartInteractiveLoginAsync(bool isEn, Action<bool, string> onComplete)
        {
            CancelLogin();

            string cp = ResolveClientPath();
            if (string.IsNullOrEmpty(cp))
            {
                if (onComplete != null) onComplete(false, isEn ? "Select an OAuth client JSON file first." : "먼저 OAuth 클라이언트 JSON 파일을 선택하세요.");
                return;
            }

            string rawClient;
            try
            {
                rawClient = File.ReadAllText(cp, Encoding.UTF8);
            }
            catch
            {
                if (onComplete != null) onComplete(false, isEn ? "Failed to read OAuth client JSON." : "OAuth JSON 파일을 읽지 못했어요.");
                return;
            }

            string clientId;
            string clientSecret;
            string perr;
            if (!ParseClientJson(rawClient, out clientId, out clientSecret, out perr))
            {
                if (onComplete != null) onComplete(false, isEn ? "Invalid OAuth client JSON format." : "OAuth JSON 형식이 올바르지 않아요.");
                return;
            }

            // Copy legacy client JSON into unified data\oauth_client.json if not already there
            if (!string.Equals(cp, _clientPath, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Directory.CreateDirectory(_app.DataDir);
                    File.WriteAllText(_clientPath, rawClient, new UTF8Encoding(false));
                }
                catch { }
            }

            _loginCancelled = false;
            _loginInProgress = true;

            ThreadPool.QueueUserWorkItem(delegate
            {
                TcpListener listener = null;
                bool ok = false;
                string errMsg = "";
                try
                {
                    listener = new TcpListener(IPAddress.Loopback, 0);
                    listener.Start();
                    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    lock (_loginLock) { _activeListener = listener; }

                    string redirectUri = "http://127.0.0.1:" + port + "/callback";
                    string state = RandomBase64Url(24);
                    string codeVerifier = RandomBase64Url(48);
                    string codeChallenge = ComputeCodeChallengeS256(codeVerifier);

                    string authUrl = "https://accounts.google.com/o/oauth2/v2/auth"
                        + "?client_id=" + Uri.EscapeDataString(clientId)
                        + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                        + "&response_type=code"
                        + "&scope=" + Uri.EscapeDataString(SCOPES)
                        + "&access_type=offline"
                        + "&prompt=consent"
                        + "&state=" + Uri.EscapeDataString(state)
                        + "&code_challenge=" + Uri.EscapeDataString(codeChallenge)
                        + "&code_challenge_method=S256";

                    _app.Log("auth", "login_started loopback_port=" + port);
                    Process.Start(authUrl);

                    string authCode = "";
                    DateTime deadline = DateTime.UtcNow.AddSeconds(180);

                    while (!_loginCancelled && DateTime.UtcNow < deadline)
                    {
                        if (!listener.Pending())
                        {
                            Thread.Sleep(100);
                            continue;
                        }

                        using (TcpClient client = listener.AcceptTcpClient())
                        {
                            client.ReceiveTimeout = 5000;
                            client.SendTimeout = 5000;
                            using (NetworkStream ns = client.GetStream())
                            {
                                byte[] buf = new byte[4096];
                                int read = ns.Read(buf, 0, buf.Length);
                                if (read <= 0) continue;
                                string reqText = Encoding.ASCII.GetString(buf, 0, read);
                                int lineEnd = reqText.IndexOf("\r\n", StringComparison.Ordinal);
                                string firstLine = lineEnd > 0 ? reqText.Substring(0, lineEnd) : reqText;
                                string[] parts = firstLine.Split(' ');
                                if (parts.Length < 2) continue;

                                string target = parts[1];
                                if (!target.StartsWith("/callback", StringComparison.OrdinalIgnoreCase))
                                {
                                    WriteHttpHtml(ns, 404, "Not Found", "Not Found");
                                    continue;
                                }

                                int qIdx = target.IndexOf('?');
                                string qs = qIdx >= 0 ? target.Substring(qIdx) : "";
                                Dictionary<string, string> q = ParseQuery(qs);

                                string retState = q.ContainsKey("state") ? q["state"] : "";
                                string retErr = q.ContainsKey("error") ? q["error"] : "";
                                string retCode = q.ContainsKey("code") ? q["code"] : "";

                                if (!string.IsNullOrEmpty(retErr))
                                {
                                    errMsg = retErr;
                                    WriteHttpHtml(ns, 200, "OK", BuildCallbackHtml(false, isEn, errMsg));
                                    break;
                                }
                                if (retState != state || string.IsNullOrEmpty(retCode))
                                {
                                    errMsg = isEn ? "Invalid OAuth callback state." : "OAuth 인증 응답이 올바르지 않아요.";
                                    WriteHttpHtml(ns, 400, "Bad Request", BuildCallbackHtml(false, isEn, errMsg));
                                    break;
                                }

                                authCode = retCode;
                                WriteHttpHtml(ns, 200, "OK", BuildCallbackHtml(true, isEn, ""));
                                break;
                            }
                        }
                    }

                    if (_loginCancelled)
                    {
                        errMsg = isEn ? "Login cancelled." : "로그인이 취소됐어요.";
                    }
                    else if (string.IsNullOrEmpty(authCode) && string.IsNullOrEmpty(errMsg))
                    {
                        errMsg = isEn ? "Login timed out (3 minutes)." : "로그인 시간이 초과됐어요 (3분).";
                    }
                    else if (!string.IsNullOrEmpty(authCode))
                    {
                        string tokBody = "code=" + Uri.EscapeDataString(authCode)
                            + "&client_id=" + Uri.EscapeDataString(clientId)
                            + "&client_secret=" + Uri.EscapeDataString(clientSecret)
                            + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                            + "&code_verifier=" + Uri.EscapeDataString(codeVerifier)
                            + "&grant_type=authorization_code";

                        string respText = PostForm("https://oauth2.googleapis.com/token", tokBody);
                        Dictionary<string, object> r = _json.Deserialize<Dictionary<string, object>>(respText);
                        string acc = DictStr(r, "access_token");
                        string refTok = DictStr(r, "refresh_token");
                        int expiresIn = 3500;
                        if (r != null && r.ContainsKey("expires_in"))
                        {
                            try { expiresIn = Convert.ToInt32(r["expires_in"]); } catch { }
                        }
                        string scope = DictStr(r, "scope");

                        if (string.IsNullOrEmpty(acc))
                        {
                            errMsg = isEn ? "Failed to receive access token." : "액세스 토큰을 받지 못했어요.";
                        }
                        else if (string.IsNullOrEmpty(refTok))
                        {
                            errMsg = isEn ? "No refresh token returned. Remove app access in Google Account and try again." : "리프레시 토큰이 발급되지 않았어요. Google 계정 권한을 해제한 뒤 다시 시도해 주세요.";
                        }
                        else
                        {
                            lock (_authLock)
                            {
                                SaveTokenEncrypted(refTok, acc, expiresIn, scope);
                            }
                            ok = true;
                            _app.Log("auth", "unified_login_ok");
                        }
                    }
                }
                catch (Exception ex)
                {
                    errMsg = SanitizeError(ex.Message);
                    _app.Log("auth", "error login: " + errMsg);
                }
                finally
                {
                    lock (_loginLock)
                    {
                        if (_activeListener == listener) _activeListener = null;
                    }
                    if (listener != null)
                    {
                        try { listener.Stop(); } catch { }
                    }
                    _loginInProgress = false;
                }

                if (onComplete != null) onComplete(ok, errMsg);
            });
        }
    }
}
