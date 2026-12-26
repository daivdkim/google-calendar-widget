using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace GoogleCalendarWidget
{
    public class WidgetRectConfig
    {
        public int x;
        public int y;
        public int w;
        public int h;
        public bool topMost = false;
        public bool visible = true;
    }

    public class TasksConfig : WidgetRectConfig
    {
        public bool showDone = true;
        public int listIndex = 0;
        public TasksConfig()
        {
            x = 455; y = 122; w = 450; h = 426;
        }
    }

    public class CalendarConfig : WidgetRectConfig
    {
        public string layoutMode = "A"; // "A" (tab) or "B" (side panel)
        public string activeTab = "calendar"; // "calendar" or "tasks"
        public bool sideOpen = true;
        public int sidePanelWidth = 280;
        public string gridMode = "auto"; // "auto" | "only" | "fixed6"
        public CalendarConfig()
        {
            x = int.MinValue; y = int.MinValue; w = 540; h = 435;
        }
    }

    public class AppConfig
    {
        public string lang = "ko"; // "ko" | "en"
        public string skippedUpdateVersion = "";
        public TasksConfig tasks = new TasksConfig();
        public CalendarConfig calendar = new CalendarConfig();
    }

    static class Program
    {
        private static Mutex _mutex;

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [STAThread]
        static void Main()
        {
            try { SetProcessDpiAwarenessContext((IntPtr)(-4)); } catch { }
            bool createdNew;
            _mutex = new Mutex(true, "Local\\GoogleCalendarWidgetSingle", out createdNew);
            if (!createdNew)
            {
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Application.Run(new GoogleCalendarApp());
            }
            catch (Exception ex)
            {
                try
                {
                    string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "widget.log");
                    File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [app] FATAL " + ex.ToString() + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
            finally
            {
                if (_mutex != null)
                {
                    try { _mutex.ReleaseMutex(); } catch { }
                    _mutex.Dispose();
                }
            }
        }
    }

    public class GoogleCalendarApp : ApplicationContext
    {
        public readonly string BinDir;
        public readonly string RootDir;
        public readonly string WwwDir;
        public readonly string DataDir;
        public readonly string UserDataDir;
        public readonly string LogPath;
        public readonly string ConfigPath;
        public readonly AppConfig Config;
        public readonly GoogleAuthService Auth;

        private readonly object _logLock = new object();
        private readonly object _cfgLock = new object();
        private readonly object _envLock = new object();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private Task<CoreWebView2Environment> _envTask = null;

        private CalendarForm _calendarForm;

        private NotifyIcon _trayIcon;
        private Icon _trayIconObj;
        private Icon _formIconObj;
        private ToolStripMenuItem _miCalendar;
        private ToolStripMenuItem _miSidePanelMode;
        private ToolStripMenuItem _miBringFront;
        private ToolStripMenuItem _miRefreshAll;
        private ToolStripMenuItem _miTopMostAll;
        private ToolStripMenuItem _miAutoStart;
        private ToolStripMenuItem _miPos;
        private ToolStripMenuItem _miCalSq;
        private ToolStripMenuItem _miCalReset;
        private ToolStripMenuItem _miLang;
        private ToolStripMenuItem _miLangKo;
        private ToolStripMenuItem _miLangEn;
        private ToolStripMenuItem _miGridMode;
        private ToolStripMenuItem _miGridAuto;
        private ToolStripMenuItem _miGridOnly;
        private ToolStripMenuItem _miGridFixed6;
        private ToolStripMenuItem _miCheckUpdate;
        private ToolStripMenuItem _miAuth;
        private ToolStripMenuItem _miExitAll;
        private bool _syncingChecks = false;
        private bool _exiting = false;

        public GoogleCalendarApp()
        {
            _json.MaxJsonLength = 16 * 1024 * 1024;
            BinDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            DirectoryInfo parent = Directory.GetParent(BinDir);
            RootDir = parent != null ? parent.FullName : BinDir;
            WwwDir = Path.Combine(RootDir, "www");
            DataDir = Path.Combine(RootDir, "data");
            Directory.CreateDirectory(DataDir);
            UserDataDir = Path.Combine(RootDir, "userdata");
            LogPath = Path.Combine(BinDir, "widget.log");
            ConfigPath = Path.Combine(BinDir, "config.json");

            Config = LoadConfig();
            Auth = new GoogleAuthService(this);
            Log("app", "start calendar_tasks root=" + RootDir);

            _formIconObj = LoadAppIcon(SystemInformation.IconSize);
            _trayIconObj = LoadAppIcon(SystemInformation.SmallIconSize);

            _calendarForm = new CalendarForm(this);
            if (_formIconObj != null)
            {
                _calendarForm.Icon = _formIconObj;
            }

            InitTray();

            if (Config.calendar.visible) _calendarForm.Show();

            SyncTrayChecks();
        }

        public Task<CoreWebView2Environment> GetWebViewEnvAsync()
        {
            lock (_envLock)
            {
                if (_envTask == null)
                {
                    Directory.CreateDirectory(UserDataDir);
                    _envTask = CoreWebView2Environment.CreateAsync(null, UserDataDir);
                }
                return _envTask;
            }
        }

        private void InitTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _miCalendar = new ToolStripMenuItem("캘린더 · 할 일 (Calendar & Tasks)");
            _miCalendar.CheckOnClick = true;
            _miCalendar.Click += delegate
            {
                if (_syncingChecks) return;
                SetWidgetVisible("calendar", _miCalendar.Checked);
            };

            _miSidePanelMode = new ToolStripMenuItem("할 일 나란히 보기");
            _miSidePanelMode.CheckOnClick = true;
            _miSidePanelMode.Click += delegate
            {
                if (_syncingChecks) return;
                if (_calendarForm != null && !_calendarForm.IsDisposed)
                {
                    _calendarForm.SetLayoutMode(_miSidePanelMode.Checked ? "B" : "A", true);
                }
            };

            _miBringFront = new ToolStripMenuItem("앞으로 가져오기");
            _miBringFront.Click += delegate { BringVisibleToFront(false); };

            _miRefreshAll = new ToolStripMenuItem("새로고침");
            _miRefreshAll.Click += delegate
            {
                Log("app", "refresh");
                if (_calendarForm != null && !_calendarForm.IsDisposed) _calendarForm.RefreshNow();
            };

            _miTopMostAll = new ToolStripMenuItem("항상 위에 고정");
            _miTopMostAll.CheckOnClick = true;
            _miTopMostAll.Click += delegate
            {
                if (_syncingChecks) return;
                bool tm = _miTopMostAll.Checked;
                Config.tasks.topMost = tm;
                if (_calendarForm != null && !_calendarForm.IsDisposed) _calendarForm.SetTopMost(tm);
                SaveConfig();
                Log("app", "topmost " + tm);
                SyncTrayChecks();
            };

            _miAutoStart = new ToolStripMenuItem("Windows 시작 시 자동 실행");
            _miAutoStart.CheckOnClick = true;
            _miAutoStart.Click += delegate
            {
                if (_syncingChecks) return;
                SetAutoStart(_miAutoStart.Checked);
            };

            _miPos = new ToolStripMenuItem("위치·크기 초기화");
            _miCalSq = new ToolStripMenuItem("정사각형 (468×468)");
            _miCalSq.Click += delegate { EnsureShown("calendar"); _calendarForm.ApplyBounds(_calendarForm.VisualBounds.Left, _calendarForm.Top, 468, 468); };
            _miCalReset = new ToolStripMenuItem("기본 위치·크기");
            _miCalReset.Click += delegate
            {
                EnsureShown("calendar");
                int x, y, w, h;
                ComputeDefaultCalendarBounds(Screen.FromControl(_calendarForm).WorkingArea, out x, out y, out w, out h);
                _calendarForm.ApplyBounds(x, y, w, h);
            };

            _miPos.DropDownItems.Add(_miCalSq);
            _miPos.DropDownItems.Add(_miCalReset);

            _miLang = new ToolStripMenuItem("언어 (Language)");
            _miLangKo = new ToolStripMenuItem("한국어");
            _miLangKo.CheckOnClick = false;
            _miLangKo.Click += delegate { SetLanguage("ko"); };
            _miLangEn = new ToolStripMenuItem("English");
            _miLangEn.CheckOnClick = false;
            _miLangEn.Click += delegate { SetLanguage("en"); };
            _miLang.DropDownItems.Add(_miLangKo);
            _miLang.DropDownItems.Add(_miLangEn);

            _miGridMode = new ToolStripMenuItem("달력 표시 방식");
            _miGridAuto = new ToolStripMenuItem("다음 달까지 (자동 5~6줄)");
            _miGridAuto.CheckOnClick = false;
            _miGridAuto.Click += delegate { SetCalendarGridMode("auto"); };
            _miGridOnly = new ToolStripMenuItem("월말까지만");
            _miGridOnly.CheckOnClick = false;
            _miGridOnly.Click += delegate { SetCalendarGridMode("only"); };
            _miGridFixed6 = new ToolStripMenuItem("6주 고정");
            _miGridFixed6.CheckOnClick = false;
            _miGridFixed6.Click += delegate { SetCalendarGridMode("fixed6"); };
            _miGridMode.DropDownItems.Add(_miGridAuto);
            _miGridMode.DropDownItems.Add(_miGridOnly);
            _miGridMode.DropDownItems.Add(_miGridFixed6);

            _miCheckUpdate = new ToolStripMenuItem("업데이트 확인");
            _miCheckUpdate.Click += delegate
            {
                if (_calendarForm != null && !_calendarForm.IsDisposed)
                {
                    _calendarForm.CheckForUpdatesNow(true);
                }
            };

            _miAuth = new ToolStripMenuItem("Google 계정 연결...");
            _miAuth.Click += delegate
            {
                if (_calendarForm != null && !_calendarForm.IsDisposed)
                {
                    _calendarForm.OpenAuthSetup();
                }
            };

            _miExitAll = new ToolStripMenuItem("종료");
            _miExitAll.Click += delegate { ExitAll(); };

            menu.Items.Add(_miCalendar);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miSidePanelMode);
            menu.Items.Add(_miBringFront);
            menu.Items.Add(_miRefreshAll);
            menu.Items.Add(_miTopMostAll);
            menu.Items.Add(_miAutoStart);
            menu.Items.Add(_miGridMode);
            menu.Items.Add(_miLang);
            menu.Items.Add(_miPos);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miAuth);
            menu.Items.Add(_miCheckUpdate);
            menu.Items.Add(_miExitAll);

            _trayIcon = new NotifyIcon();
            _trayIcon.Text = "구글 캘린더 · 할 일";
            _trayIcon.Icon = _trayIconObj ?? SystemIcons.Application;
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { BringVisibleToFront(true); };
            ApplyTrayLanguage();
        }

        public static string GetAppVersion()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                object[] attrs = asm.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (attrs != null && attrs.Length > 0)
                {
                    string v = UpdateChecker.NormalizeVersion(((AssemblyInformationalVersionAttribute)attrs[0]).InformationalVersion);
                    if (!string.IsNullOrEmpty(v)) return v;
                }
                Version ver = asm.GetName().Version;
                if (ver != null) return ver.Major + "." + ver.Minor + "." + Math.Max(0, ver.Build);
            }
            catch { }
            return "1.0.0";
        }

        public void SetSkippedUpdateVersion(string version)
        {
            string norm = UpdateChecker.NormalizeVersion(version);
            Config.skippedUpdateVersion = norm;
            SaveConfig();
            Log("app", "skip_update_version=" + norm);
        }

        public void SetLanguage(string lang)
        {
            string norm = (lang == "en") ? "en" : "ko";
            Config.lang = norm;
            SaveConfig();
            Log("app", "lang=" + norm);
            ApplyTrayLanguage();
            SyncTrayChecks();
            if (_calendarForm != null && !_calendarForm.IsDisposed) _calendarForm.OnLanguageChanged();
        }

        private void ApplyTrayLanguage()
        {
            if (_miCalendar == null) return;
            bool en = (Config.lang == "en");
            _miCalendar.Text = en ? "Calendar & Tasks" : "캘린더 · 할 일 (Calendar & Tasks)";
            _miSidePanelMode.Text = en ? "Tasks Side-by-Side" : "할 일 나란히 보기";
            _miBringFront.Text = en ? "Bring to Front" : "앞으로 가져오기";
            _miRefreshAll.Text = en ? "Refresh" : "새로고침";
            _miTopMostAll.Text = en ? "Always on Top" : "항상 위에 고정";
            if (_miAutoStart != null) _miAutoStart.Text = en ? "Start with Windows" : "Windows 시작 시 자동 실행";
            _miLang.Text = en ? "Language" : "언어 (Language)";
            if (_miGridMode != null) _miGridMode.Text = en ? "Calendar Grid" : "달력 표시 방식";
            if (_miGridAuto != null) _miGridAuto.Text = en ? "Auto (5–6 rows)" : "다음 달까지 (자동 5~6줄)";
            if (_miGridOnly != null) _miGridOnly.Text = en ? "Current Month Only" : "월말까지만";
            if (_miGridFixed6 != null) _miGridFixed6.Text = en ? "Fixed 6 Weeks" : "6주 고정";
            _miPos.Text = en ? "Reset Position / Size" : "위치·크기 초기화";
            _miCalSq.Text = en ? "Square (468×468)" : "정사각형 (468×468)";
            _miCalReset.Text = en ? "Default Position & Size" : "기본 위치·크기";
            if (_miAuth != null) _miAuth.Text = en ? "Google Account Setup..." : "Google 계정 연결...";
            if (_miCheckUpdate != null) _miCheckUpdate.Text = en ? "Check for Updates" : "업데이트 확인";
            _miExitAll.Text = en ? "Quit" : "종료";
            if (_trayIcon != null) _trayIcon.Text = en ? "Google Calendar & Tasks" : "구글 캘린더 · 할 일";
        }

        private void EnsureShown(string key)
        {
            SetWidgetVisible(key, true);
        }

        public void SetWidgetVisible(string key, bool visible)
        {
            if (key == "calendar" || key == "tasks")
            {
                Config.calendar.visible = visible;
                if (visible) { _calendarForm.Show(); _calendarForm.BringToFront(); }
                else { _calendarForm.Hide(); }
            }
            SaveConfig();
            Log("app", "visible " + key + "=" + visible);
            SyncTrayChecks();
        }

        private void BringVisibleToFront(bool showAllIfNone)
        {
            if (!Config.calendar.visible && showAllIfNone)
            {
                Config.calendar.visible = true;
                SaveConfig();
                SyncTrayChecks();
            }
            if (Config.calendar.visible && !_calendarForm.IsDisposed) { _calendarForm.Show(); _calendarForm.BringToFront(); }
        }

        public void SyncTrayChecks()
        {
            if (_miCalendar == null) return;
            _syncingChecks = true;
            try
            {
                _miCalendar.Checked = Config.calendar.visible;
                if (_miSidePanelMode != null)
                    _miSidePanelMode.Checked = (Config.calendar.layoutMode == "B");
                _miTopMostAll.Checked = Config.calendar.topMost;
                if (_miAutoStart != null) _miAutoStart.Checked = IsAutoStartEnabled();
                if (_miLangKo != null) _miLangKo.Checked = (Config.lang != "en");
                if (_miLangEn != null) _miLangEn.Checked = (Config.lang == "en");
                if (_miGridAuto != null) _miGridAuto.Checked = (Config.calendar.gridMode == "auto");
                if (_miGridOnly != null) _miGridOnly.Checked = (Config.calendar.gridMode == "only");
                if (_miGridFixed6 != null) _miGridFixed6.Checked = (Config.calendar.gridMode == "fixed6");
            }
            finally
            {
                _syncingChecks = false;
            }
        }

        public void ExitAll()
        {
            if (_exiting) return;
            _exiting = true;
            Log("app", "exit_all");
            if (Auth != null) Auth.CancelLogin();
            SaveConfig();

            SnapWidgetForm[] forms = new SnapWidgetForm[] { _calendarForm };
            for (int i = 0; i < forms.Length; i++)
            {
                if (forms[i] != null && !forms[i].IsDisposed)
                {
                    forms[i].AllowClose = true;
                    try { forms[i].Close(); } catch { }
                    try { forms[i].Dispose(); } catch { }
                }
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_trayIconObj != null && _trayIconObj != SystemIcons.Application)
            {
                _trayIconObj.Dispose();
                _trayIconObj = null;
            }
            if (_formIconObj != null && _formIconObj != SystemIcons.Application)
            {
                _formIconObj.Dispose();
                _formIconObj = null;
            }
            ExitThread();
        }

        private Icon LoadAppIcon(Size preferredSize)
        {
            try
            {
                string icoPath = Path.Combine(BinDir, "app.ico");
                if (File.Exists(icoPath))
                {
                    return new Icon(icoPath, preferredSize);
                }
            }
            catch { }
            try
            {
                Icon assoc = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (assoc != null) return assoc;
            }
            catch { }
            return SystemIcons.Application;
        }

        public static void ComputeDefaultCalendarBounds(Rectangle wa, out int x, out int y, out int w, out int h)
        {
            w = Math.Min(540, Math.Max(360, wa.Width - 24));
            h = Math.Min(435, Math.Max(300, wa.Height - 24));
            x = Math.Max(wa.Left, wa.Right - w);
            y = wa.Top;
        }

        private AppConfig LoadConfig()
        {
            Rectangle primaryWa = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1280, 720);
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string raw = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    AppConfig cfg = _json.Deserialize<AppConfig>(raw);
                    if (cfg != null)
                    {
                        if (cfg.lang != "en") cfg.lang = "ko";
                        if (cfg.tasks == null) cfg.tasks = new TasksConfig();
                        if (cfg.calendar == null) cfg.calendar = new CalendarConfig();
                        if (cfg.calendar.layoutMode != "A" && cfg.calendar.layoutMode != "B") cfg.calendar.layoutMode = "A";
                        if (cfg.calendar.activeTab != "calendar" && cfg.calendar.activeTab != "tasks") cfg.calendar.activeTab = "calendar";
                        if (cfg.calendar.sidePanelWidth < 240) cfg.calendar.sidePanelWidth = 280;
                        if (cfg.calendar.sidePanelWidth > 420) cfg.calendar.sidePanelWidth = 420;
                        if (cfg.calendar.gridMode != "only" && cfg.calendar.gridMode != "fixed6") cfg.calendar.gridMode = "auto";
                        if (cfg.calendar.x == int.MinValue || cfg.calendar.y == int.MinValue)
                        {
                            int dx, dy, dw, dh;
                            ComputeDefaultCalendarBounds(primaryWa, out dx, out dy, out dw, out dh);
                            cfg.calendar.x = dx;
                            cfg.calendar.y = dy;
                            if (cfg.calendar.w < 360) cfg.calendar.w = dw;
                            if (cfg.calendar.h < 300) cfg.calendar.h = dh;
                        }
                        return cfg;
                    }
                }
            }
            catch { }
            AppConfig fresh = new AppConfig();
            int fx, fy, fw, fh;
            ComputeDefaultCalendarBounds(primaryWa, out fx, out fy, out fw, out fh);
            fresh.calendar.x = fx;
            fresh.calendar.y = fy;
            fresh.calendar.w = fw;
            fresh.calendar.h = fh;
            return fresh;
        }

        private const string RUN_REG_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RUN_VALUE_NAME = "GoogleCalendarWidget";

        private static string LegacyStartupShortcutPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "GoogleCalendarWidget.lnk");
        }

        public bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RUN_REG_KEY, false))
                {
                    if (key != null)
                    {
                        string val = Convert.ToString(key.GetValue(RUN_VALUE_NAME, ""));
                        if (!string.IsNullOrEmpty(val)) return true;
                    }
                }
            }
            catch { }
            try
            {
                if (File.Exists(LegacyStartupShortcutPath())) return true;
            }
            catch { }
            return false;
        }

        public bool SetAutoStart(bool enable)
        {
            bool ok = false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RUN_REG_KEY, true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            key.SetValue(RUN_VALUE_NAME, "\"" + Application.ExecutablePath + "\"");
                        }
                        else
                        {
                            key.DeleteValue(RUN_VALUE_NAME, false);
                        }
                        ok = true;
                    }
                }
            }
            catch (Exception ex)
            {
                Log("app", "error autostart: " + ex.Message);
            }
            try
            {
                string lnk = LegacyStartupShortcutPath();
                if (File.Exists(lnk)) File.Delete(lnk);
            }
            catch { }
            Log("app", "autostart=" + enable + " ok=" + ok);
            SyncTrayChecks();
            if (_calendarForm != null && !_calendarForm.IsDisposed) _calendarForm.RefreshStateUi();
            return ok;
        }

        public void SetCalendarGridMode(string mode)
        {
            string norm = (mode == "only" || mode == "fixed6") ? mode : "auto";
            Config.calendar.gridMode = norm;
            SaveConfig();
            Log("app", "grid_mode=" + norm);
            SyncTrayChecks();
            if (_calendarForm != null && !_calendarForm.IsDisposed) _calendarForm.RefreshStateUi();
        }

        public void SaveConfig()
        {
            lock (_cfgLock)
            {
                try
                {
                    string raw = _json.Serialize(Config);
                    File.WriteAllText(ConfigPath, raw, Encoding.UTF8);
                }
                catch { }
            }
        }

        public void Log(string tag, string msg)
        {
            lock (_logLock)
            {
                try
                {
                    File.AppendAllText(
                        LogPath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + tag + "] " + msg + Environment.NewLine,
                        Encoding.UTF8
                    );
                }
                catch { }
            }
        }
    }
}
