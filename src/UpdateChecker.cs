using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace GoogleCalendarWidget
{
    public class UpdateChecker
    {
        public const string LATEST_API_URL = "https://api.github.com/repos/daivdkim/google-calendar-widget/releases/latest";
        public const string RELEASES_PAGE_URL = "https://github.com/daivdkim/google-calendar-widget/releases";

        private readonly GoogleCalendarApp _app;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly object _lock = new object();

        private bool _busy = false;
        private bool _hasChecked = false;
        private DateTime _lastSuccessUtc = DateTime.MinValue;
        private string _latestVersion = "";
        private string _releaseUrl = RELEASES_PAGE_URL;
        private string[] _notes = new string[0];

        public UpdateChecker(GoogleCalendarApp app)
        {
            _app = app;
        }

        public static string NormalizeVersion(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring(1).Trim();
            }
            int cut = s.IndexOfAny(new char[] { '-', '+' });
            if (cut >= 0) s = s.Substring(0, cut).Trim();
            if (string.IsNullOrEmpty(s)) return "";

            string[] parts = s.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return "";
            int major, minor, patch = 0;
            if (!int.TryParse(parts[0], out major) || major < 0) return "";
            if (!int.TryParse(parts[1], out minor) || minor < 0) return "";
            if (parts.Length >= 3)
            {
                if (!int.TryParse(parts[2], out patch) || patch < 0) return "";
            }
            return major + "." + minor + "." + patch;
        }

        public static bool IsNewerVersion(string currentVer, string latestVer)
        {
            string cNorm = NormalizeVersion(currentVer);
            string lNorm = NormalizeVersion(latestVer);
            if (string.IsNullOrEmpty(cNorm) || string.IsNullOrEmpty(lNorm)) return false;

            string[] cp = cNorm.Split('.');
            string[] lp = lNorm.Split('.');
            int cm = int.Parse(cp[0]), cn = int.Parse(cp[1]), cb = int.Parse(cp[2]);
            int lm = int.Parse(lp[0]), ln = int.Parse(lp[1]), lb = int.Parse(lp[2]);

            if (lm != cm) return lm > cm;
            if (ln != cn) return ln > cn;
            return lb > cb;
        }

        public static string[] ParseReleaseNotes(string body, int maxBullets)
        {
            if (string.IsNullOrEmpty(body)) return new string[0];
            if (maxBullets <= 0) maxBullets = 4;

            List<string> items = new List<string>();
            string[] lines = body.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            bool inChecksumSection = false;

            for (int i = 0; i < lines.Length && items.Count < maxBullets; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;

                if (line.StartsWith("#"))
                {
                    inChecksumSection = (line.IndexOf("checksum", StringComparison.OrdinalIgnoreCase) >= 0);
                    continue;
                }
                if (inChecksumSection) continue;

                if (line.StartsWith("- ") || line.StartsWith("* "))
                {
                    string item = line.Substring(2).Trim();
                    if (item.IndexOf("SHA-256", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (Regex.IsMatch(item, "^GoogleCalendarWidget-v[0-9.]+", RegexOptions.IgnoreCase)) continue;
                    if (item.IndexOf(".zip", StringComparison.OrdinalIgnoreCase) >= 0 && item.IndexOf("bytes", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (item.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) >= 0 && item.IndexOf("bytes", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    item = item.Replace("**", "").Replace("`", "");
                    item = Regex.Replace(item, "\\s+", " ").Trim();
                    if (item.Length > 120) item = item.Substring(0, 117).TrimEnd() + "...";
                    if (!string.IsNullOrEmpty(item)) items.Add(item);
                }
            }
            return items.ToArray();
        }

        public Dictionary<string, object> BuildCurrentPayload(string currentVersion, string skippedVersion, bool manual, bool ok)
        {
            string curNorm = NormalizeVersion(currentVersion);
            if (string.IsNullOrEmpty(curNorm)) curNorm = "0.0.0";

            string latest;
            string url;
            string[] notes;
            bool checkedOk;
            lock (_lock)
            {
                latest = _latestVersion;
                url = string.IsNullOrEmpty(_releaseUrl) ? RELEASES_PAGE_URL : _releaseUrl;
                notes = _notes ?? new string[0];
                checkedOk = _hasChecked;
            }

            bool hasUpdate = checkedOk && IsNewerVersion(curNorm, latest);
            string skipNorm = NormalizeVersion(skippedVersion);
            bool skipped = hasUpdate && !string.IsNullOrEmpty(skipNorm) && string.Equals(skipNorm, latest, StringComparison.OrdinalIgnoreCase);

            Dictionary<string, object> d = new Dictionary<string, object>();
            d["manual"] = manual;
            d["ok"] = ok;
            d["currentVersion"] = curNorm;
            d["latestVersion"] = string.IsNullOrEmpty(latest) ? curNorm : latest;
            d["hasUpdate"] = hasUpdate;
            d["skipped"] = skipped;
            d["releaseUrl"] = url;
            d["notes"] = notes;
            return d;
        }

        public void CheckAsync(bool manual, string currentVersion, string skippedVersion, Action<Dictionary<string, object>> onComplete)
        {
            lock (_lock)
            {
                if (_busy) return;
                if (!manual && _lastSuccessUtc != DateTime.MinValue && (DateTime.UtcNow - _lastSuccessUtc).TotalHours < 24.0)
                {
                    return;
                }
                _busy = true;
            }

            string curNorm = NormalizeVersion(currentVersion);
            if (string.IsNullOrEmpty(curNorm)) curNorm = "0.0.0";

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false;
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LATEST_API_URL);
                    req.Method = "GET";
                    req.Accept = "application/vnd.github+json";
                    req.UserAgent = "GoogleCalendarWidget/" + curNorm;
                    req.Timeout = 8000;
                    req.ReadWriteTimeout = 8000;

                    string raw = "";
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    {
                        if (rs != null)
                        {
                            using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                            {
                                raw = sr.ReadToEnd();
                            }
                        }
                    }

                    Dictionary<string, object> obj = _json.Deserialize<Dictionary<string, object>>(raw);
                    if (obj != null)
                    {
                        bool isDraft = obj.ContainsKey("draft") && obj["draft"] != null && Convert.ToBoolean(obj["draft"]);
                        bool isPre = obj.ContainsKey("prerelease") && obj["prerelease"] != null && Convert.ToBoolean(obj["prerelease"]);
                        string tag = obj.ContainsKey("tag_name") && obj["tag_name"] != null ? Convert.ToString(obj["tag_name"]) : "";
                        string htmlUrl = obj.ContainsKey("html_url") && obj["html_url"] != null ? Convert.ToString(obj["html_url"]) : "";
                        string body = obj.ContainsKey("body") && obj["body"] != null ? Convert.ToString(obj["body"]) : "";

                        string latestNorm = NormalizeVersion(tag);
                        if (!isDraft && !isPre && !string.IsNullOrEmpty(latestNorm))
                        {
                            string safeUrl = RELEASES_PAGE_URL;
                            if (!string.IsNullOrEmpty(htmlUrl) &&
                                htmlUrl.StartsWith("https://github.com/daivdkim/google-calendar-widget", StringComparison.OrdinalIgnoreCase))
                            {
                                safeUrl = htmlUrl;
                            }
                            string[] parsedNotes = ParseReleaseNotes(body, 4);

                            lock (_lock)
                            {
                                _latestVersion = latestNorm;
                                _releaseUrl = safeUrl;
                                _notes = parsedNotes;
                                _hasChecked = true;
                                _lastSuccessUtc = DateTime.UtcNow;
                            }
                            ok = true;
                            bool newer = IsNewerVersion(curNorm, latestNorm);
                            _app.Log("app", "update_check_ok current=" + curNorm + " latest=" + latestNorm + " hasUpdate=" + newer);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (manual)
                    {
                        _app.Log("app", "update_check_err " + ex.GetType().Name);
                    }
                    else
                    {
                        _app.Log("app", "update_check_skip");
                    }
                }
                finally
                {
                    lock (_lock) { _busy = false; }
                }

                if (onComplete != null)
                {
                    Dictionary<string, object> payload = BuildCurrentPayload(curNorm, skippedVersion, manual, ok);
                    onComplete(payload);
                }
            });
        }
    }
}
