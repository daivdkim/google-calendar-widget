using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace GoogleCalendarWidget
{
    public class CalendarForm : SnapWidgetForm
    {
        private const uint SWP_NOZORDER_FLAG = 0x0004;
        private const uint SWP_NOACTIVATE_FLAG = 0x0010;

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        private readonly GoogleCalendarApp _app;
        private readonly TasksService _tasksService;
        private readonly UpdateChecker _updateChecker;
        private readonly string _wwwDir;
        private readonly string _dataDir;
        private readonly string _clientSecretPath;
        private readonly string _tokenDatPath;
        private readonly string _icalUrlPath;
        private readonly string _feedPath;
        private readonly string _holCachePath;
        private readonly string _holCacheEnPath;
        private readonly string _birthdaysCachePath;
        private readonly string _pendingPath;
        private readonly string _deletedPath;
        private readonly string _statusPath;

        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly object _apiLock = new object();
        private readonly object _authLock = new object();
        private volatile bool _apiBusy = false;
        private volatile bool _holCacheBusy = false;
        private volatile bool _bdayBusy = false;

        private string _accessToken = "";
        private DateTime _accessExpiresUtc = DateTime.MinValue;
        private DateTime _lastFetchUtc = DateTime.MinValue;
        private DateTime _lastBdayFetchUtc = DateTime.MinValue;
        private string _lastPushedHash = "";
        private bool _isExpanded = false;
        private bool _anchorRight = false;
        private bool _programmaticResize = false;
        private bool _initializing = true;

        private System.Windows.Forms.Timer _rgnFallbackTimer;
        private System.Windows.Forms.Timer _updateStartTimer;
        private System.Windows.Forms.Timer _updateTimer;
        private int _animSeq = 0;
        private bool _rgnClipped = false;
        private Rectangle _lastRgnRect = Rectangle.Empty;

        private int GetSideW()
        {
            return Math.Max(240, Math.Min(420, _app.Config.calendar.sidePanelWidth));
        }

        protected override int VisualInsetLeft
        {
            get { return (!_isExpanded && _anchorRight) ? GetSideW() : 0; }
        }

        protected override int VisualInsetRight
        {
            get { return (!_isExpanded && !_anchorRight) ? GetSideW() : 0; }
        }

        public static void ClampVisibleBoundsToWorkAreas(Rectangle[] workAreas, Rectangle primaryWa, ref int visX, ref int visY, ref int baseW, ref int baseH)
        {
            baseW = Math.Max(360, baseW);
            baseH = Math.Max(300, baseH);

            Rectangle targetWa = primaryWa;
            long bestArea = 0;
            if (workAreas != null && workAreas.Length > 0)
            {
                Rectangle cur = new Rectangle(visX, visY, baseW, baseH);
                for (int i = 0; i < workAreas.Length; i++)
                {
                    Rectangle inter = Rectangle.Intersect(cur, workAreas[i]);
                    long area = (long)Math.Max(0, inter.Width) * (long)Math.Max(0, inter.Height);
                    if (area > bestArea)
                    {
                        bestArea = area;
                        targetWa = workAreas[i];
                    }
                }
            }

            if (targetWa.Width > 0) baseW = Math.Min(baseW, Math.Max(360, targetWa.Width));
            if (targetWa.Height > 0) baseH = Math.Min(baseH, Math.Max(300, targetWa.Height));

            if (bestArea == 0)
            {
                visX = Math.Max(targetWa.Left, targetWa.Right - baseW);
                visY = targetWa.Top;
            }
            else
            {
                if (visX < targetWa.Left) visX = targetWa.Left;
                if (visX + baseW > targetWa.Right) visX = Math.Max(targetWa.Left, targetWa.Right - baseW);
                if (visY < targetWa.Top) visY = targetWa.Top;
                if (visY + baseH > targetWa.Bottom) visY = Math.Max(targetWa.Top, targetWa.Bottom - baseH);
            }
        }

        private static void ClampVisibleBoundsToScreens(ref int visX, ref int visY, ref int baseW, ref int baseH)
        {
            Screen[] screens = Screen.AllScreens;
            Rectangle[] areas = new Rectangle[screens.Length];
            for (int i = 0; i < screens.Length; i++) areas[i] = screens[i].WorkingArea;
            Rectangle primary = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1280, 720);
            ClampVisibleBoundsToWorkAreas(areas, primary, ref visX, ref visY, ref baseW, ref baseH);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (this.IsDisposed || _initializing) return;
                    CalendarConfig cfg = _app.Config.calendar;
                    int x = cfg.x;
                    int y = cfg.y;
                    int w = Math.Max(360, cfg.w);
                    int h = Math.Max(300, cfg.h);
                    ClampVisibleBoundsToScreens(ref x, ref y, ref w, ref h);
                    if (x != cfg.x || y != cfg.y || w != cfg.w || h != cfg.h)
                    {
                        _app.Log("calendar", "display_changed_clamp from=(" + cfg.x + "," + cfg.y + "," + cfg.w + "x" + cfg.h + ") to=(" + x + "," + y + "," + w + "x" + h + ")");
                        ApplyBounds(x, y, w, h);
                    }
                });
            }
            catch { }
        }

        private void ComputeBackingBounds(int visX, int visY, int baseW, int baseH, out int formX, out int formW, out bool anchorRight)
        {
            int sideW = GetSideW();
            formW = baseW + sideW;
            Rectangle wa = Screen.FromRectangle(new Rectangle(visX, visY, baseW, baseH)).WorkingArea;
            if (visX + formW > wa.Right)
            {
                anchorRight = true;
                formX = Math.Max(wa.Left, (visX + baseW) - formW);
            }
            else
            {
                anchorRight = false;
                formX = visX;
            }
        }

        private void ApplyWindowRegion(bool clippedToCompact)
        {
            if (!this.IsHandleCreated || this.IsDisposed) return;
            if (!clippedToCompact)
            {
                if (_rgnClipped || _lastRgnRect != Rectangle.Empty)
                {
                    SetWindowRgn(this.Handle, IntPtr.Zero, false);
                    _rgnClipped = false;
                    _lastRgnRect = Rectangle.Empty;
                }
                return;
            }
            int sideW = GetSideW();
            int rx1 = _anchorRight ? sideW : 0;
            int rx2 = _anchorRight ? this.Width : Math.Max(100, this.Width - sideW);
            int rw = Math.Max(1, rx2 - rx1);
            int rh = Math.Max(1, this.Height);
            Rectangle target = new Rectangle(rx1, 0, rw, rh);
            if (_rgnClipped && _lastRgnRect == target) return;
            IntPtr rgn = CreateRectRgn(target.Left, target.Top, target.Right, target.Bottom);
            SetWindowRgn(this.Handle, rgn, false);
            _rgnClipped = true;
            _lastRgnRect = target;
        }

        private const string PUBLIC_HOLIDAY_ICS_URL = "https://calendar.google.com/calendar/ical/ko.south_korea%23holiday%40group.v.calendar.google.com/public/basic.ics";
        private const string PUBLIC_HOLIDAY_ICS_URL_EN = "https://calendar.google.com/calendar/ical/en.south_korea%23holiday%40group.v.calendar.google.com/public/basic.ics";

        public CalendarForm(GoogleCalendarApp app)
        {
            _app = app;
            _tasksService = new TasksService(_app, OnTasksStateChanged);
            _updateChecker = new UpdateChecker(_app);
            _json.MaxJsonLength = 16 * 1024 * 1024;
            _wwwDir = Path.Combine(_app.WwwDir, "calendar");
            _dataDir = Path.Combine(_app.DataDir, "calendar");
            Directory.CreateDirectory(_dataDir);

            _clientSecretPath = Path.Combine(_dataDir, "client_secret.json");
            _tokenDatPath = Path.Combine(_dataDir, "token.dat");
            _icalUrlPath = Path.Combine(_dataDir, "ical_url.txt");
            _feedPath = Path.Combine(_dataDir, "feed.ics");
            _holCachePath = Path.Combine(_dataDir, "holidays_cache.ics");
            _holCacheEnPath = Path.Combine(_dataDir, "holidays_cache_en.ics");
            _birthdaysCachePath = Path.Combine(_dataDir, "birthdays_cache.json");
            _pendingPath = Path.Combine(_dataDir, "pending.json");
            _deletedPath = Path.Combine(_dataDir, "deleted.json");
            _statusPath = Path.Combine(_dataDir, "status.json");

            DrawNativeCard = false;
            InsetX = 0;
            InsetY = 0;
            CornerRadius = 16f;
            CardFillColor = Color.Transparent;
            CardBorderColor = Color.Transparent;
            WebBgColor = Color.Transparent;

            CalendarConfig cfg = _app.Config.calendar;
            int visX = cfg.x;
            int visY = cfg.y;
            int baseW = Math.Max(360, cfg.w);
            int baseH = Math.Max(300, cfg.h);
            ClampVisibleBoundsToScreens(ref visX, ref visY, ref baseW, ref baseH);
            if (visX != cfg.x || visY != cfg.y || baseW != cfg.w || baseH != cfg.h)
            {
                _app.Log("calendar", "clamped_init from=(" + cfg.x + "," + cfg.y + "," + cfg.w + "x" + cfg.h + ") to=(" + visX + "," + visY + "," + baseW + "x" + baseH + ")");
                cfg.x = visX;
                cfg.y = visY;
                cfg.w = baseW;
                cfg.h = baseH;
            }
            int sideW = GetSideW();
            bool wantExpanded = (cfg.layoutMode == "B" && cfg.sideOpen);

            this.Text = "GoogleCalendar WebView2";
            _programmaticResize = true;
            try
            {
                int formX;
                int formW;
                bool anchorRight;
                ComputeBackingBounds(visX, visY, baseW, baseH, out formX, out formW, out anchorRight);
                _anchorRight = anchorRight;
                _isExpanded = wantExpanded;
                this.Bounds = new Rectangle(formX, visY, formW, baseH);
                this.MinimumSize = new Size(360 + sideW, 300);
            }
            finally
            {
                _programmaticResize = false;
                _initializing = false;
            }
            this.TopMost = cfg.topMost;

            InitWebViewControl();

            _rgnFallbackTimer = new System.Windows.Forms.Timer();
            _rgnFallbackTimer.Interval = 350;
            _rgnFallbackTimer.Tick += delegate
            {
                _rgnFallbackTimer.Stop();
                if (!_isExpanded && !this.IsDisposed)
                {
                    ApplyWindowRegion(true);
                }
            };

            _updateStartTimer = new System.Windows.Forms.Timer();
            _updateStartTimer.Interval = 5000;
            _updateStartTimer.Tick += delegate
            {
                _updateStartTimer.Stop();
                CheckForUpdatesNow(false);
            };
            _updateStartTimer.Start();

            _updateTimer = new System.Windows.Forms.Timer();
            _updateTimer.Interval = 6 * 60 * 60 * 1000;
            _updateTimer.Tick += delegate
            {
                CheckForUpdatesNow(false);
            };
            _updateTimer.Start();

            _app.Log("calendar", "init x=" + cfg.x + " y=" + cfg.y + " baseW=" + baseW + " h=" + baseH + " backX=" + this.Left + " backW=" + this.Width + " anchorRight=" + _anchorRight + " mode=" + cfg.layoutMode + " tab=" + cfg.activeTab + " sideOpen=" + cfg.sideOpen + " topMost=" + this.TopMost);

            this.Load += OnWidgetLoad;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        public void OnLanguageChanged()
        {
            RefreshHolidayCacheAsync(false);
            PushStateSnapshot(true);
        }

        public void RefreshNow()
        {
            RunFetchAsync(false);
            RefreshHolidayCacheAsync(true);
            RefreshBirthdaysAsync(true);
            _tasksService.RefreshNow();
        }

        public void CheckForUpdatesNow(bool manual)
        {
            if (manual)
            {
                _app.SetWidgetVisible("calendar", true);
            }
            string curVer = GoogleCalendarApp.GetAppVersion();
            string skippedVer = _app.Config.skippedUpdateVersion ?? "";
            _updateChecker.CheckAsync(manual, curVer, skippedVer, delegate(Dictionary<string, object> upd)
            {
                PostUpdateState(upd);
            });
        }

        private void PostUpdateState(Dictionary<string, object> upd)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (!_webReady || !_jsReady || _webView == null || _webView.CoreWebView2 == null) return;
                    try
                    {
                        Dictionary<string, object> msg = new Dictionary<string, object>();
                        msg["type"] = "updateState";
                        msg["update"] = upd;
                        _webView.CoreWebView2.PostWebMessageAsJson(_json.Serialize(msg));
                    }
                    catch { }
                });
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindowRegion(!_isExpanded);
        }

        private void ApplyAtomicBounds(int x, int y, int w, int h)
        {
            this.SuspendLayout();
            try
            {
                if (this.IsHandleCreated)
                {
                    SetWindowPos(this.Handle, IntPtr.Zero, x, y, w, h, SWP_NOZORDER_FLAG | SWP_NOACTIVATE_FLAG);
                }
                else
                {
                    this.Bounds = new Rectangle(x, y, w, h);
                }
                LayoutWebView();
            }
            finally
            {
                this.ResumeLayout(false);
            }
            this.Invalidate();
        }

        private void StopRgnTimer()
        {
            if (_rgnFallbackTimer != null) _rgnFallbackTimer.Stop();
        }

        public void SetLayoutMode(string mode, bool? sideOpenOverride)
        {
            CalendarConfig cfg = _app.Config.calendar;
            string normMode = (mode == "B") ? "B" : "A";
            cfg.layoutMode = normMode;
            if (sideOpenOverride.HasValue)
            {
                cfg.sideOpen = sideOpenOverride.Value;
            }
            bool wantExpanded = (cfg.layoutMode == "B" && cfg.sideOpen);
            if (wantExpanded)
            {
                cfg.activeTab = "calendar";
            }

            _app.SaveConfig();
            _app.SyncTrayChecks();
            _app.Log("calendar", "layout_mode=" + cfg.layoutMode + " sideOpen=" + cfg.sideOpen + " wantExpanded=" + wantExpanded + " curExpanded=" + _isExpanded);

            if (wantExpanded == _isExpanded)
            {
                PushStateSnapshot(true);
                return;
            }

            _isExpanded = wantExpanded;
            _animSeq++;
            int seq = _animSeq;

            if (_isExpanded)
            {
                StopRgnTimer();
                // Unclip full backing window immediately (the extra region is transparent -> 0 visible pixel change)
                ApplyWindowRegion(false);
            }
            else
            {
                // Keep window unclipped while CSS slides the card closed; re-clip on animSettled or fallback
                if (_rgnFallbackTimer != null)
                {
                    _rgnFallbackTimer.Stop();
                    _rgnFallbackTimer.Start();
                }
            }

            if (_webReady && _jsReady && _webView != null && _webView.CoreWebView2 != null)
            {
                Dictionary<string, object> msg = new Dictionary<string, object>();
                msg["type"] = "animateLayout";
                msg["seq"] = seq;
                msg["expanded"] = _isExpanded;
                msg["anchorRight"] = _anchorRight;
                msg["layoutMode"] = cfg.layoutMode;
                msg["sideOpen"] = cfg.sideOpen;
                msg["compactW"] = Math.Max(360, cfg.w);
                msg["sidePanelW"] = GetSideW();
                try
                {
                    _webView.CoreWebView2.PostWebMessageAsJson(_json.Serialize(msg));
                }
                catch { }
            }
            else
            {
                if (!_isExpanded) ApplyWindowRegion(true);
                PushStateSnapshot(true);
            }
        }

        public void SetTopMost(bool value)
        {
            _app.Config.calendar.topMost = value;
            _app.Config.tasks.topMost = value;
            this.TopMost = value;
            PushStateSnapshot(true);
        }

        public void ApplyBounds(int visX, int visY, int visW, int visH)
        {
            CalendarConfig cfg = _app.Config.calendar;
            int baseW = Math.Max(360, visW);
            int baseH = Math.Max(300, visH);
            ClampVisibleBoundsToScreens(ref visX, ref visY, ref baseW, ref baseH);
            cfg.x = visX;
            cfg.y = visY;
            cfg.w = baseW;
            cfg.h = baseH;
            _programmaticResize = true;
            try
            {
                int formX;
                int formW;
                bool anchorRight;
                ComputeBackingBounds(visX, visY, baseW, baseH, out formX, out formW, out anchorRight);
                _anchorRight = anchorRight;
                ApplyAtomicBounds(formX, visY, formW, baseH);
                ApplyWindowRegion(!_isExpanded);
            }
            finally
            {
                _programmaticResize = false;
            }
            _app.SaveConfig();
            PushStateSnapshot(true);
        }

        protected override void OnBoundsLiveChanged()
        {
            if (_initializing || _programmaticResize) return;
            if (this.WindowState == FormWindowState.Normal)
            {
                CalendarConfig cfg = _app.Config.calendar;
                int sideW = GetSideW();
                cfg.y = this.Top;
                if (this.Height >= 300) cfg.h = this.Height;
                int newW = Math.Max(360, this.Width - sideW);
                cfg.w = newW;
                cfg.x = this.Left + VisualInsetLeft;
                if (!_isExpanded) ApplyWindowRegion(true);
            }
        }

        protected override void OnBoundsCommitted()
        {
            if (_initializing || _programmaticResize) return;
            if (this.WindowState == FormWindowState.Normal)
            {
                OnBoundsLiveChanged();
                ApplyWindowRegion(!_isExpanded);
                _app.SaveConfig();
                PushStateSnapshot(true);
            }
        }

        protected override void OnHiddenByUser()
        {
            _app.Config.calendar.visible = false;
            _app.SaveConfig();
            _app.SyncTrayChecks();
        }

        protected override void OnWidgetShutdown()
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            StopRgnTimer();
            if (_rgnFallbackTimer != null) { try { _rgnFallbackTimer.Dispose(); } catch { } _rgnFallbackTimer = null; }
            if (_updateStartTimer != null) { try { _updateStartTimer.Stop(); _updateStartTimer.Dispose(); } catch { } _updateStartTimer = null; }
            if (_updateTimer != null) { try { _updateTimer.Stop(); _updateTimer.Dispose(); } catch { } _updateTimer = null; }
            _tasksService.Stop();
            _app.Log("calendar", "exit");
        }

        private void OnTasksStateChanged(Dictionary<string, object> tasksPayload)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
                    try
                    {
                        Dictionary<string, object> msg = new Dictionary<string, object>();
                        msg["type"] = "tasksState";
                        msg["tasks"] = tasksPayload;
                        _webView.CoreWebView2.PostWebMessageAsJson(_json.Serialize(msg));
                    }
                    catch (Exception ex)
                    {
                        _app.Log("tasks", "error post_tasks_state: " + SanitizeError(ex.Message));
                    }
                });
            }
            catch { }
        }

        private async void OnWidgetLoad(object sender, EventArgs e)
        {
            EnableDwmTransparency();
            try
            {
                CoreWebView2Environment env = await _app.GetWebViewEnvAsync();
                await _webView.EnsureCoreWebView2Async(env);

                CoreWebView2 core = _webView.CoreWebView2;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.IsZoomControlEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.AreDevToolsEnabled = true;

                core.SetVirtualHostNameToFolderMapping("gcalwidget.local", _app.WwwDir, CoreWebView2HostResourceAccessKind.Allow);
                core.WebMessageReceived += OnWebMessageReceived;
                core.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs args)
                {
                    _app.Log("calendar", "nav_completed ok=" + args.IsSuccess + " status=" + args.WebErrorStatus);
                    if (args.IsSuccess && _jsReady)
                    {
                        PushStateSnapshot(true);
                    }
                };

                _webReady = true;
                _app.Log("calendar", "webview_ready version=" + core.Environment.BrowserVersionString);
                core.Navigate("https://gcalwidget.local/calendar/index.html");

                RunFetchAsync(false);
                RefreshHolidayCacheAsync(false);
                RefreshBirthdaysAsync(false);
                _tasksService.Start();
            }
            catch (Exception ex)
            {
                _app.Log("calendar", "error webview_init: " + SanitizeError(ex.Message));
                MessageBox.Show("Calendar WebView2 초기화 실패:\n" + ex.Message, "구글 캘린더", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string raw = e.WebMessageAsJson;
                Dictionary<string, object> msg = _json.Deserialize<Dictionary<string, object>>(raw);
                if (msg == null || !msg.ContainsKey("type")) return;
                string type = Convert.ToString(msg["type"]);

                if (type == "ready")
                {
                    _jsReady = true;
                    _app.Log("calendar", "js_ready");
                    PushStateSnapshot(true);
                }
                else if (type == "refresh")
                {
                    RefreshNow();
                }
                else if (type == "autoRefresh")
                {
                    RunFetchAsync(true);
                }
                else if (type == "add")
                {
                    string date = msg.ContainsKey("date") ? Convert.ToString(msg["date"]) : "";
                    string time = msg.ContainsKey("time") ? Convert.ToString(msg["time"]) : "";
                    string title = msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "";
                    RunAddAsync(date, time, title);
                }
                else if (type == "delete")
                {
                    string uid = msg.ContainsKey("uid") ? Convert.ToString(msg["uid"]) : "";
                    string start = msg.ContainsKey("start") ? Convert.ToString(msg["start"]) : "";
                    string all = msg.ContainsKey("all") ? Convert.ToString(msg["all"]) : "0";
                    string rec = msg.ContainsKey("rec") ? Convert.ToString(msg["rec"]) : "0";
                    RunDeleteAsync(uid, start, all, rec);
                }
                else if (type == "drag")
                {
                    BeginNativeDrag();
                }
                else if (type == "resize")
                {
                    string edge = msg.ContainsKey("edge") ? Convert.ToString(msg["edge"]) : "bottom";
                    BeginNativeResize(edge);
                }
                else if (type == "toggleTopMost")
                {
                    bool tm = !_app.Config.calendar.topMost;
                    SetTopMost(tm);
                    _app.SaveConfig();
                    _app.SyncTrayChecks();
                    _app.Log("calendar", "toggle_topmost " + tm);
                }
                else if (type == "toggleAutoStart")
                {
                    _app.SetAutoStart(!_app.IsAutoStartEnabled());
                }
                else if (type == "setGridMode")
                {
                    string gm = msg.ContainsKey("mode") ? Convert.ToString(msg["mode"]) : "auto";
                    _app.SetCalendarGridMode(gm);
                }
                else if (type == "squareSize")
                {
                    ApplyBounds(this.Left + VisualInsetLeft, this.Top, 468, 468);
                }
                else if (type == "snapOriginalPos" || type == "resetPos")
                {
                    int dx, dy, dw, dh;
                    GoogleCalendarApp.ComputeDefaultCalendarBounds(Screen.FromControl(this).WorkingArea, out dx, out dy, out dw, out dh);
                    ApplyBounds(dx, dy, dw, dh);
                }
                else if (type == "animSettled")
                {
                    int seq = 0;
                    if (msg.ContainsKey("seq") && msg["seq"] != null)
                    {
                        try { seq = Convert.ToInt32(msg["seq"]); } catch { }
                    }
                    if (seq == _animSeq)
                    {
                        StopRgnTimer();
                        if (!_isExpanded)
                        {
                            ApplyWindowRegion(true);
                        }
                        _app.Log("calendar", "anim_done expanded=" + _isExpanded + " visX=" + (this.Left + VisualInsetLeft) + " backW=" + this.Width);
                    }
                }
                else if (type == "setLayoutMode")
                {
                    string mode = msg.ContainsKey("mode") ? Convert.ToString(msg["mode"]) : "A";
                    bool? sideOpenOpt = null;
                    if (msg.ContainsKey("sideOpen") && msg["sideOpen"] != null)
                    {
                        sideOpenOpt = Convert.ToBoolean(msg["sideOpen"]);
                    }
                    SetLayoutMode(mode, sideOpenOpt);
                }
                else if (type == "setActiveTab")
                {
                    string tab = msg.ContainsKey("tab") ? Convert.ToString(msg["tab"]) : "calendar";
                    _app.Config.calendar.activeTab = (tab == "tasks") ? "tasks" : "calendar";
                    _app.SaveConfig();
                    PushStateSnapshot(true);
                }
                else if (type == "setSideOpen")
                {
                    bool open = msg.ContainsKey("open") && Convert.ToBoolean(msg["open"]);
                    SetLayoutMode("B", open);
                }
                else if (type == "tasksQueue")
                {
                    string payload = msg.ContainsKey("payload") ? Convert.ToString(msg["payload"]) : "";
                    if (!string.IsNullOrEmpty(payload)) _tasksService.EnqueueOp(payload);
                }
                else if (type == "tasksAutoRefresh")
                {
                    _tasksService.AutoRefresh();
                }
                else if (type == "tasksCancelAdd")
                {
                    string lk = msg.ContainsKey("localKey") ? Convert.ToString(msg["localKey"]) : "";
                    _tasksService.CancelAdd(lk);
                }
                else if (type == "tasksSaveConfig")
                {
                    if (msg.ContainsKey("showDone"))
                    {
                        _app.Config.tasks.showDone = Convert.ToBoolean(msg["showDone"]);
                        _app.SaveConfig();
                    }
                }
                else if (type == "setLang")
                {
                    string l = msg.ContainsKey("lang") ? Convert.ToString(msg["lang"]) : "ko";
                    _app.SetLanguage(l);
                }
                else if (type == "pickOAuthClient")
                {
                    HandlePickOAuthClient();
                }
                else if (type == "startOAuthLogin")
                {
                    HandleStartOAuthLogin();
                }
                else if (type == "cancelOAuthLogin")
                {
                    if (_app.Auth != null) _app.Auth.CancelLogin();
                    PostAuthResult("cancel", true, "");
                }
                else if (type == "disconnectOAuth")
                {
                    if (_app.Auth != null) _app.Auth.Disconnect();
                    if (_tasksService != null) _tasksService.ResetAuthAndRefresh();
                    PostAuthResult("disconnect", true, "");
                    PushStateSnapshot(true);
                }
                else if (type == "openExternalUrl")
                {
                    string url = msg.ContainsKey("url") ? Convert.ToString(msg["url"]) : "";
                    if (!string.IsNullOrEmpty(url) &&
                        (url.StartsWith("https://console.cloud.google.com/", StringComparison.OrdinalIgnoreCase)
                         || url.StartsWith("https://github.com/daivdkim/google-calendar-widget", StringComparison.OrdinalIgnoreCase)))
                    {
                        try { System.Diagnostics.Process.Start(url); } catch { }
                    }
                }
                else if (type == "checkUpdate")
                {
                    CheckForUpdatesNow(true);
                }
                else if (type == "skipUpdateVersion")
                {
                    string ver = msg.ContainsKey("version") ? Convert.ToString(msg["version"]) : "";
                    _app.SetSkippedUpdateVersion(ver);
                    Dictionary<string, object> upd = _updateChecker.BuildCurrentPayload(GoogleCalendarApp.GetAppVersion(), _app.Config.skippedUpdateVersion, false, true);
                    PostUpdateState(upd);
                }
                else if (type == "exit")
                {
                    _app.SetWidgetVisible("calendar", false);
                }
                else if (type == "log")
                {
                    string text = msg.ContainsKey("text") ? Convert.ToString(msg["text"]) : "";
                    _app.Log("calendar", "js: " + text);
                }
            }
            catch (Exception ex)
            {
                _app.Log("calendar", "error web_msg: " + SanitizeError(ex.Message));
            }
        }

        private static string SanitizeError(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return "";
            string s = Regex.Replace(msg, "https?://\\S+", "(url)");
            return Regex.Replace(s, "(access_token|refresh_token|client_secret)\"?\\s*[:=]\\s*\"?[^\",&\\s]+", "$1=***");
        }

        private static string DictStr(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return "";
            return Convert.ToString(d[key]);
        }

        private static List<Dictionary<string, object>> ToDictList(object obj)
        {
            List<Dictionary<string, object>> res = new List<Dictionary<string, object>>();
            if (obj == null || obj is string) return res;
            IEnumerable en = obj as IEnumerable;
            if (en == null) return res;
            foreach (object el in en)
            {
                Dictionary<string, object> d = el as Dictionary<string, object>;
                if (d != null) res.Add(d);
            }
            return res;
        }

        private static string ReadTextSafe(string path)
        {
            try
            {
                if (!File.Exists(path)) return "";
                byte[] buf = File.ReadAllBytes(path);
                if (buf.Length >= 2 && buf[0] == 0xFF && buf[1] == 0xFE)
                    return Encoding.Unicode.GetString(buf, 2, buf.Length - 2);
                if (buf.Length >= 3 && buf[0] == 0xEF && buf[1] == 0xBB && buf[2] == 0xBF)
                    return Encoding.UTF8.GetString(buf, 3, buf.Length - 3);
                return Encoding.UTF8.GetString(buf);
            }
            catch
            {
                return "";
            }
        }

        private static long NowUnix()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        private string WriteStatus(string msg)
        {
            Dictionary<string, object> st = new Dictionary<string, object>();
            st["msg"] = msg;
            st["t"] = NowUnix();
            string s = _json.Serialize(st);
            try { File.WriteAllText(_statusPath, s, new UTF8Encoding(false)); } catch { }
            return s;
        }

        private static byte[] HexToBytes(string hex)
        {
            string clean = Regex.Replace(hex ?? "", @"\s+", "");
            if (clean.Length == 0 || (clean.Length % 2) != 0)
                throw new InvalidOperationException("token.dat 형식 오류");
            byte[] bytes = new byte[clean.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(clean.Substring(i * 2, 2), 16);
            }
            return bytes;
        }

        private string GetCalendarAccessToken()
        {
            if (_app.Auth != null && _app.Auth.HasUnifiedToken)
            {
                return _app.Auth.GetAccessToken();
            }
            lock (_authLock)
            {
                if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow.AddMinutes(2) < _accessExpiresUtc)
                {
                    return _accessToken;
                }
                if (!File.Exists(_tokenDatPath)) throw new FileNotFoundException("token.dat 없음");
                if (!File.Exists(_clientSecretPath)) throw new FileNotFoundException("client_secret.json 없음");

                string csRaw = File.ReadAllText(_clientSecretPath, Encoding.UTF8);
                Dictionary<string, object> csObj = _json.Deserialize<Dictionary<string, object>>(csRaw);
                Dictionary<string, object> c = null;
                if (csObj != null)
                {
                    if (csObj.ContainsKey("installed")) c = csObj["installed"] as Dictionary<string, object>;
                    else if (csObj.ContainsKey("web")) c = csObj["web"] as Dictionary<string, object>;
                }
                if (c == null) throw new InvalidOperationException("client_secret.json 형식 오류");

                string clientId = DictStr(c, "client_id");
                string clientSecret = DictStr(c, "client_secret");

                string hex = File.ReadAllText(_tokenDatPath, Encoding.ASCII).Trim();
                byte[] enc = HexToBytes(hex);
                byte[] dec = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                string refreshToken = Encoding.Unicode.GetString(dec).TrimEnd('\0');

                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                string body = "client_id=" + Uri.EscapeDataString(clientId)
                    + "&client_secret=" + Uri.EscapeDataString(clientSecret)
                    + "&refresh_token=" + Uri.EscapeDataString(refreshToken)
                    + "&grant_type=refresh_token";
                byte[] bodyBytes = Encoding.UTF8.GetBytes(body);

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://oauth2.googleapis.com/token");
                req.Method = "POST";
                req.ContentType = "application/x-www-form-urlencoded";
                req.ContentLength = bodyBytes.Length;
                req.Timeout = 15000;
                req.ReadWriteTimeout = 15000;
                using (Stream st = req.GetRequestStream())
                {
                    st.Write(bodyBytes, 0, bodyBytes.Length);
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
                Dictionary<string, object> tok = _json.Deserialize<Dictionary<string, object>>(respText);
                _accessToken = DictStr(tok, "access_token");
                int expiresIn = 3500;
                if (tok != null && tok.ContainsKey("expires_in"))
                {
                    try { expiresIn = Convert.ToInt32(tok["expires_in"]); } catch { }
                }
                _accessExpiresUtc = DateTime.UtcNow.AddSeconds(expiresIn);
                return _accessToken;
            }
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

        private void PrunePendingAndDeleted(string feedText)
        {
            long now = NowUnix();
            try
            {
                if (File.Exists(_pendingPath))
                {
                    string raw = ReadTextSafe(_pendingPath);
                    object parsed = string.IsNullOrWhiteSpace(raw) ? null : _json.DeserializeObject(raw);
                    List<Dictionary<string, object>> list = ToDictList(parsed);
                    List<Dictionary<string, object>> keep = new List<Dictionary<string, object>>();
                    HashSet<string> uids = new HashSet<string>(StringComparer.Ordinal);
                    string unfolded = Regex.Replace(feedText ?? "", "\r?\n[ \t]", "");
                    foreach (Match m in Regex.Matches(unfolded, @"(?m)^UID:(.+)$"))
                    {
                        uids.Add(m.Groups[1].Value.Trim());
                    }
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> p = list[i];
                        string uid = DictStr(p, "uid");
                        long added = 0;
                        if (p.ContainsKey("added")) { try { added = Convert.ToInt64(p["added"]); } catch { } }
                        if (string.IsNullOrEmpty(uid) || uids.Contains(uid) || (now - added) > 86400) continue;
                        keep.Add(p);
                    }
                    if (keep.Count > 0) File.WriteAllText(_pendingPath, _json.Serialize(keep), new UTF8Encoding(false));
                    else File.Delete(_pendingPath);
                }
            }
            catch { }

            try
            {
                if (File.Exists(_deletedPath))
                {
                    string raw = ReadTextSafe(_deletedPath);
                    object parsed = string.IsNullOrWhiteSpace(raw) ? null : _json.DeserializeObject(raw);
                    List<Dictionary<string, object>> list = ToDictList(parsed);
                    List<Dictionary<string, object>> keep = new List<Dictionary<string, object>>();
                    for (int i = 0; i < list.Count; i++)
                    {
                        Dictionary<string, object> d = list[i];
                        long added = 0;
                        if (d.ContainsKey("added")) { try { added = Convert.ToInt64(d["added"]); } catch { } }
                        if ((now - added) < 86400) keep.Add(d);
                    }
                    if (keep.Count > 0) File.WriteAllText(_deletedPath, _json.Serialize(keep), new UTF8Encoding(false));
                    else File.Delete(_deletedPath);
                }
            }
            catch { }
        }

        private static string EscapeIcsText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
        }

        private static bool TryFormatIcsDateTimeUtc(string iso, out string formatted)
        {
            formatted = "";
            if (string.IsNullOrEmpty(iso)) return false;
            DateTimeOffset dto;
            if (!DateTimeOffset.TryParse(iso, out dto)) return false;
            formatted = dto.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'");
            return true;
        }

        private bool FetchEventsViaApiSync()
        {
            string token = GetCalendarAccessToken();
            int yr = DateTime.Now.Year;
            string tMin = (yr - 1) + "-01-01T00:00:00Z";
            string tMax = (yr + 2) + "-12-31T23:59:59Z";
            string uri = "https://www.googleapis.com/calendar/v3/calendars/primary/events"
                + "?singleEvents=true&timeMin=" + Uri.EscapeDataString(tMin)
                + "&timeMax=" + Uri.EscapeDataString(tMax)
                + "&maxResults=2500&fields=items(id,iCalUID,summary,start,end,status,recurringEventId)";

            string raw = ApiRequest("GET", uri, token, null);
            Dictionary<string, object> resp = _json.Deserialize<Dictionary<string, object>>(raw);
            List<Dictionary<string, object>> items = ToDictList(resp != null && resp.ContainsKey("items") ? resp["items"] : null);

            StringBuilder sb = new StringBuilder();
            sb.Append("BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//GoogleCalendarWidget//UnifiedAPI//EN\r\n");
            int written = 0;
            for (int i = 0; i < items.Count; i++)
            {
                Dictionary<string, object> ev = items[i];
                if (string.Equals(DictStr(ev, "status"), "cancelled", StringComparison.OrdinalIgnoreCase)) continue;
                Dictionary<string, object> sObj = ev.ContainsKey("start") ? ev["start"] as Dictionary<string, object> : null;
                Dictionary<string, object> eObj = ev.ContainsKey("end") ? ev["end"] as Dictionary<string, object> : null;
                if (sObj == null) continue;

                string sDate = DictStr(sObj, "date");
                string sDt = DictStr(sObj, "dateTime");
                string eDate = eObj != null ? DictStr(eObj, "date") : "";
                string eDt = eObj != null ? DictStr(eObj, "dateTime") : "";

                string dtStartLine = "";
                string dtEndLine = "";
                if (!string.IsNullOrEmpty(sDate))
                {
                    dtStartLine = "DTSTART;VALUE=DATE:" + sDate.Replace("-", "");
                    if (!string.IsNullOrEmpty(eDate)) dtEndLine = "DTEND;VALUE=DATE:" + eDate.Replace("-", "");
                }
                else
                {
                    string fs;
                    if (!TryFormatIcsDateTimeUtc(sDt, out fs)) continue;
                    dtStartLine = "DTSTART:" + fs;
                    string fe;
                    if (TryFormatIcsDateTimeUtc(eDt, out fe)) dtEndLine = "DTEND:" + fe;
                }

                string uid = DictStr(ev, "iCalUID");
                if (string.IsNullOrEmpty(uid)) uid = DictStr(ev, "id");
                string title = DictStr(ev, "summary");
                string recId = DictStr(ev, "recurringEventId");

                sb.Append("BEGIN:VEVENT\r\n");
                if (!string.IsNullOrEmpty(uid)) sb.Append("UID:").Append(uid).Append("\r\n");
                sb.Append(dtStartLine).Append("\r\n");
                if (!string.IsNullOrEmpty(dtEndLine)) sb.Append(dtEndLine).Append("\r\n");
                sb.Append("SUMMARY:").Append(EscapeIcsText(title)).Append("\r\n");
                if (!string.IsNullOrEmpty(recId)) sb.Append("X-GCAL-REC:1\r\n");
                sb.Append("END:VEVENT\r\n");
                written++;
            }
            sb.Append("END:VCALENDAR\r\n");
            string text = sb.ToString();
            File.WriteAllText(_feedPath, text, new UTF8Encoding(false));
            PrunePendingAndDeleted(text);
            _app.Log("calendar", "fetch_api_ok count=" + written + " feedLen=" + text.Length);
            return true;
        }

        private bool FetchFeedSync()
        {
            if (_app.Auth != null && _app.Auth.HasUnifiedToken)
            {
                try
                {
                    return FetchEventsViaApiSync();
                }
                catch (Exception ex)
                {
                    _app.Log("calendar", "error fetch_api: " + SanitizeError(ex.Message));
                    if (!File.Exists(_icalUrlPath)) return false;
                }
            }
            if (!File.Exists(_icalUrlPath))
            {
                if (_app.Auth != null && _app.Auth.HasLegacyToken)
                {
                    _app.Log("calendar", "error ical_url_missing");
                }
                return false;
            }
            string url = File.ReadAllText(_icalUrlPath, Encoding.UTF8).Trim();
            if (string.IsNullOrEmpty(url))
            {
                _app.Log("calendar", "error ical_url_empty");
                return false;
            }

            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36";
            req.Timeout = 20000;
            req.ReadWriteTimeout = 20000;

            string text = "";
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            {
                if (rs != null)
                {
                    using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                    {
                        text = sr.ReadToEnd();
                    }
                }
            }
            if (string.IsNullOrEmpty(text) || text.IndexOf("BEGIN:VCALENDAR", StringComparison.Ordinal) < 0)
            {
                _app.Log("calendar", "error fetch_invalid_ics");
                return false;
            }

            File.WriteAllText(_feedPath, text, new UTF8Encoding(false));
            PrunePendingAndDeleted(text);
            _app.Log("calendar", "fetch_ok feedLen=" + text.Length);
            return true;
        }

        public void OpenAuthSetup()
        {
            try
            {
                this.Show();
                this.BringToFront();
            }
            catch { }
            if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
            try
            {
                Dictionary<string, object> msg = new Dictionary<string, object>();
                msg["type"] = "openAuthSetup";
                msg["auth"] = (_app.Auth != null) ? _app.Auth.GetStatusPayload() : new Dictionary<string, object>();
                _webView.CoreWebView2.PostWebMessageAsJson(_json.Serialize(msg));
            }
            catch (Exception ex)
            {
                _app.Log("calendar", "error open_auth: " + SanitizeError(ex.Message));
            }
        }

        private void PostAuthResult(string action, bool ok, string message)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
                    try
                    {
                        Dictionary<string, object> msg = new Dictionary<string, object>();
                        msg["type"] = "authResult";
                        msg["action"] = action;
                        msg["ok"] = ok;
                        msg["message"] = message ?? "";
                        msg["auth"] = (_app.Auth != null) ? _app.Auth.GetStatusPayload() : new Dictionary<string, object>();
                        _webView.CoreWebView2.PostWebMessageAsJson(_json.Serialize(msg));
                    }
                    catch { }
                });
            }
            catch { }
        }

        private void HandlePickOAuthClient()
        {
            if (_app.Auth == null) return;
            bool en = (_app.Config.lang == "en");
            try
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Title = en ? "Select Google OAuth 2.0 Client JSON" : "Google OAuth 2.0 클라이언트 JSON 선택";
                    dlg.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                    dlg.CheckFileExists = true;
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    string err;
                    bool ok = _app.Auth.ImportClientJson(dlg.FileName, out err);
                    string msg = ok
                        ? (en ? "OAuth client JSON imported." : "OAuth JSON 파일이 등록됐어요.")
                        : (en ? ("Invalid JSON file (" + err + ")") : ("올바른 OAuth JSON 파일이 아니에요 (" + err + ")"));
                    PostAuthResult("pick", ok, msg);
                }
            }
            catch (Exception ex)
            {
                PostAuthResult("pick", false, SanitizeError(ex.Message));
            }
        }

        private void HandleStartOAuthLogin()
        {
            if (_app.Auth == null) return;
            bool en = (_app.Config.lang == "en");
            _app.Auth.StartInteractiveLoginAsync(en, delegate(bool ok, string err)
            {
                if (ok)
                {
                    if (_tasksService != null) _tasksService.ResetAuthAndRefresh();
                    RunFetchAsync(false);
                    RefreshBirthdaysAsync(true);
                    PostAuthResult("login", true, en ? "Connected with unified OAuth 2.0!" : "통합 OAuth 2.0 연결 완료!");
                    if (!this.IsDisposed && this.IsHandleCreated)
                    {
                        this.BeginInvoke((MethodInvoker)delegate { PushStateSnapshot(true); });
                    }
                }
                else
                {
                    PostAuthResult("login", false, err);
                }
            });
            PostAuthResult("loginStarted", true, "");
        }

        public void RefreshStateUi()
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((MethodInvoker)delegate { PushStateSnapshot(true); });
            }
            catch { }
        }

        private void PushStateSnapshot(bool force)
        {
            if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
            try
            {
                string feedIcs = ReadTextSafe(_feedPath);
                bool isEn = (_app.Config.lang == "en");
                string holidaysIcs = (isEn && File.Exists(_holCacheEnPath)) ? ReadTextSafe(_holCacheEnPath) : ReadTextSafe(_holCachePath);
                string pendingJson = ReadTextSafe(_pendingPath);
                string deletedJson = ReadTextSafe(_deletedPath);
                string statusJson = ReadTextSafe(_statusPath);
                string birthdaysJson = ReadTextSafe(_birthdaysCachePath);

                string feedMtime = "";
                try
                {
                    if (File.Exists(_feedPath))
                        feedMtime = File.GetLastWriteTime(_feedPath).ToString("HH:mm");
                }
                catch { }

                Dictionary<string, object> cfg = new Dictionary<string, object>();
                cfg["topMost"] = _app.Config.calendar.topMost;
                cfg["autoStart"] = _app.IsAutoStartEnabled();
                cfg["gridMode"] = _app.Config.calendar.gridMode;
                cfg["lang"] = _app.Config.lang;
                cfg["layoutMode"] = _app.Config.calendar.layoutMode;
                cfg["activeTab"] = _app.Config.calendar.activeTab;
                cfg["sideOpen"] = _app.Config.calendar.sideOpen;
                cfg["sidePanelWidth"] = GetSideW();
                cfg["compactWidth"] = Math.Max(360, _app.Config.calendar.w);
                cfg["expanded"] = _isExpanded;
                cfg["anchorRight"] = _anchorRight;
                cfg["showDone"] = _app.Config.tasks.showDone;

                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["type"] = "state";
                payload["feedIcs"] = feedIcs;
                payload["holidaysIcs"] = holidaysIcs;
                payload["birthdaysJson"] = birthdaysJson;
                payload["pendingJson"] = pendingJson;
                payload["deletedJson"] = deletedJson;
                payload["statusJson"] = statusJson;
                payload["feedMtime"] = feedMtime;
                payload["config"] = cfg;
                payload["auth"] = (_app.Auth != null) ? _app.Auth.GetStatusPayload() : new Dictionary<string, object>();
                payload["update"] = _updateChecker.BuildCurrentPayload(GoogleCalendarApp.GetAppVersion(), _app.Config.skippedUpdateVersion, false, true);
                payload["tasks"] = _tasksService.BuildStatePayload();

                string jsonStr = _json.Serialize(payload);
                if (!force && jsonStr == _lastPushedHash) return;
                _lastPushedHash = jsonStr;

                _webView.CoreWebView2.PostWebMessageAsJson(jsonStr);
            }
            catch (Exception ex)
            {
                _app.Log("calendar", "error push_state: " + SanitizeError(ex.Message));
            }
        }

        private void PostOpDone(string op, bool ok, string statusJson)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    PushStateSnapshot(true);
                    if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
                    try
                    {
                        Dictionary<string, object> msg = new Dictionary<string, object>();
                        msg["type"] = "opDone";
                        msg["op"] = op;
                        msg["ok"] = ok;
                        msg["statusJson"] = statusJson ?? "";
                        _webView.CoreWebView2.PostWebMessageAsJson(_json.Serialize(msg));
                    }
                    catch (Exception ex)
                    {
                        _app.Log("calendar", "error post_op_done: " + SanitizeError(ex.Message));
                    }
                });
            }
            catch { }
        }

        private void RefreshHolidayCacheAsync(bool force)
        {
            if (_holCacheBusy) return;
            bool isEn = (_app.Config.lang == "en");
            string targetPath = isEn ? _holCacheEnPath : _holCachePath;
            string targetUrl = isEn ? PUBLIC_HOLIDAY_ICS_URL_EN : PUBLIC_HOLIDAY_ICS_URL;
            try
            {
                if (!force && File.Exists(targetPath))
                {
                    TimeSpan age = DateTime.UtcNow - File.GetLastWriteTimeUtc(targetPath);
                    if (age.TotalHours < 24.0 && new FileInfo(targetPath).Length > 1000) return;
                }
            }
            catch { }

            _holCacheBusy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(targetUrl);
                    req.UserAgent = "Mozilla/5.0";
                    req.Timeout = 10000;
                    req.ReadWriteTimeout = 10000;
                    string text = "";
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream stream = resp.GetResponseStream())
                    {
                        if (stream != null)
                        {
                            using (StreamReader sr = new StreamReader(stream, Encoding.UTF8))
                            {
                                text = sr.ReadToEnd();
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(text) && text.IndexOf("BEGIN:VCALENDAR", StringComparison.Ordinal) >= 0)
                    {
                        File.WriteAllText(targetPath, text, new UTF8Encoding(false));
                        _app.Log("calendar", "hol_cache_updated lang=" + (isEn ? "en" : "ko") + " len=" + text.Length);
                        if (!this.IsDisposed && this.IsHandleCreated)
                        {
                            this.BeginInvoke((MethodInvoker)delegate { PushStateSnapshot(true); });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _app.Log("calendar", "error hol_cache: " + SanitizeError(ex.Message));
                }
                finally
                {
                    _holCacheBusy = false;
                }
            });
        }

        private void RefreshBirthdaysAsync(bool force)
        {
            if (_bdayBusy) return;
            bool hasAuth = (_app.Auth != null && _app.Auth.HasUnifiedToken) || File.Exists(_tokenDatPath);
            if (!hasAuth) return;
            if (!force && File.Exists(_birthdaysCachePath) && (DateTime.UtcNow - _lastBdayFetchUtc).TotalMinutes < 30.0) return;
            _bdayBusy = true;
            _lastBdayFetchUtc = DateTime.UtcNow;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string token = GetCalendarAccessToken();
                    int yr = DateTime.Now.Year;
                    string tMin = (yr - 1) + "-01-01T00:00:00Z";
                    string tMax = (yr + 2) + "-12-31T23:59:59Z";
                    string uri = "https://www.googleapis.com/calendar/v3/calendars/addressbook%23contacts%40group.v.calendar.google.com/events"
                        + "?singleEvents=true&timeMin=" + Uri.EscapeDataString(tMin)
                        + "&timeMax=" + Uri.EscapeDataString(tMax)
                        + "&maxResults=250&fields=items(id,summary,start,end)";

                    string raw = ApiRequest("GET", uri, token, null);
                    Dictionary<string, object> resp = _json.Deserialize<Dictionary<string, object>>(raw);
                    List<Dictionary<string, object>> evs = ToDictList(resp != null && resp.ContainsKey("items") ? resp["items"] : null);

                    List<Dictionary<string, object>> outList = new List<Dictionary<string, object>>();
                    for (int i = 0; i < evs.Count; i++)
                    {
                        Dictionary<string, object> ev = evs[i];
                        Dictionary<string, object> sObj = ev.ContainsKey("start") ? ev["start"] as Dictionary<string, object> : null;
                        Dictionary<string, object> eObj = ev.ContainsKey("end") ? ev["end"] as Dictionary<string, object> : null;
                        string s = DictStr(sObj, "date");
                        if (string.IsNullOrEmpty(s)) s = DictStr(sObj, "dateTime");
                        if (string.IsNullOrEmpty(s)) continue;
                        string e = DictStr(eObj, "date");
                        if (string.IsNullOrEmpty(e)) e = DictStr(eObj, "dateTime");
                        string title = DictStr(ev, "summary");
                        if (string.IsNullOrEmpty(title)) title = "생일";

                        Dictionary<string, object> item = new Dictionary<string, object>();
                        item["id"] = DictStr(ev, "id");
                        item["title"] = title;
                        item["start"] = s;
                        item["end"] = e;
                        outList.Add(item);
                    }

                    File.WriteAllText(_birthdaysCachePath, _json.Serialize(outList), new UTF8Encoding(false));
                    _app.Log("calendar", "bday_fetch_ok count=" + outList.Count);
                    if (!this.IsDisposed && this.IsHandleCreated)
                    {
                        this.BeginInvoke((MethodInvoker)delegate { PushStateSnapshot(true); });
                    }
                }
                catch (Exception ex)
                {
                    _app.Log("calendar", "error bday_fetch: " + SanitizeError(ex.Message));
                }
                finally
                {
                    _bdayBusy = false;
                }
            });
        }

        private void RunFetchAsync(bool isAuto)
        {
            if (_apiBusy) return;
            double minGap = isAuto ? 8.0 : 2.0;
            if ((DateTime.UtcNow - _lastFetchUtc).TotalSeconds < minGap) return;
            _lastFetchUtc = DateTime.UtcNow;

            ThreadPool.QueueUserWorkItem(delegate
            {
                lock (_apiLock)
                {
                    if (_apiBusy) return;
                    _apiBusy = true;
                    bool ok = false;
                    try
                    {
                        ok = FetchFeedSync();
                    }
                    catch (Exception ex)
                    {
                        _app.Log("calendar", "error fetch: " + SanitizeError(ex.Message));
                    }
                    finally
                    {
                        _apiBusy = false;
                    }
                    PostOpDone("refresh", ok, ReadTextSafe(_statusPath));
                }
            });
        }

        private static DateTime ParseTimeToken(DateTime baseDate, string token)
        {
            Match m = Regex.Match(token, @"^(\d{1,2}):?(\d{2})?$");
            if (!m.Success) throw new FormatException("time");
            int h = int.Parse(m.Groups[1].Value);
            int mi = m.Groups[2].Success && m.Groups[2].Value.Length > 0 ? int.Parse(m.Groups[2].Value) : 0;
            if (h > 23 || mi > 59) throw new FormatException("time");
            return baseDate.AddHours(h).AddMinutes(mi);
        }

        private void RunAddAsync(string date, string time, string title)
        {
            string cleanDate = (date ?? "").Trim();
            string cleanTime = (time ?? "").Trim();
            string cleanTitle = (title ?? "").Trim();

            if (!Regex.IsMatch(cleanDate, @"^\d{4}-\d{2}-\d{2}$") || cleanTitle.Length == 0)
            {
                PostOpDone("add", false, WriteStatus("실패: 입력값 확인"));
                return;
            }

            DateTime d;
            DateTime s;
            DateTime e;
            bool allday = true;
            try
            {
                d = DateTime.ParseExact(cleanDate, "yyyy-MM-dd", null);
                s = d;
                e = d.AddDays(1);
                if (cleanTime.Length > 0)
                {
                    string tt = Regex.Replace(cleanTime, @"\s", "").Replace("~", "-");
                    string[] p = tt.Split(new char[] { '-' }, 2);
                    s = ParseTimeToken(d, p[0]);
                    e = (p.Length > 1 && p[1].Length > 0) ? ParseTimeToken(d, p[1]) : s.AddHours(1);
                    if (e <= s) e = e.AddDays(1);
                    allday = false;
                }
            }
            catch
            {
                PostOpDone("add", false, WriteStatus("실패: 시간 형식 (예 14:00)"));
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                lock (_apiLock)
                {
                    _apiBusy = true;
                    bool ok = false;
                    string stJson = "";
                    try
                    {
                        string token = GetCalendarAccessToken();
                        Dictionary<string, object> startObj = new Dictionary<string, object>();
                        Dictionary<string, object> endObj = new Dictionary<string, object>();
                        if (allday)
                        {
                            startObj["date"] = s.ToString("yyyy-MM-dd");
                            endObj["date"] = e.ToString("yyyy-MM-dd");
                        }
                        else
                        {
                            startObj["dateTime"] = s.ToString("yyyy-MM-dd'T'HH:mm:ss'+09:00'");
                            startObj["timeZone"] = "Asia/Seoul";
                            endObj["dateTime"] = e.ToString("yyyy-MM-dd'T'HH:mm:ss'+09:00'");
                            endObj["timeZone"] = "Asia/Seoul";
                        }
                        Dictionary<string, object> body = new Dictionary<string, object>();
                        body["summary"] = cleanTitle;
                        body["start"] = startObj;
                        body["end"] = endObj;

                        string raw = ApiRequest("POST", "https://www.googleapis.com/calendar/v3/calendars/primary/events", token, _json.Serialize(body));
                        Dictionary<string, object> ev = _json.Deserialize<Dictionary<string, object>>(raw);
                        string iCalUid = DictStr(ev, "iCalUID");

                        List<Dictionary<string, object>> pl = new List<Dictionary<string, object>>();
                        if (File.Exists(_pendingPath))
                        {
                            pl = ToDictList(_json.DeserializeObject(ReadTextSafe(_pendingPath)));
                        }
                        Dictionary<string, object> pe = new Dictionary<string, object>();
                        pe["uid"] = iCalUid;
                        pe["s"] = s.ToString("yyyy-MM-dd'T'HH:mm:ss");
                        pe["e"] = e.ToString("yyyy-MM-dd'T'HH:mm:ss");
                        pe["a"] = allday;
                        pe["t"] = cleanTitle;
                        pe["added"] = NowUnix();
                        pl.Add(pe);
                        File.WriteAllText(_pendingPath, _json.Serialize(pl), new UTF8Encoding(false));

                        stJson = WriteStatus("저장 완료");
                        _app.Log("calendar", "add_ok date=" + cleanDate);
                        try { FetchFeedSync(); } catch { }
                        ok = true;
                    }
                    catch (Exception ex)
                    {
                        string sm = SanitizeError(ex.Message);
                        _app.Log("calendar", "error add: " + sm);
                        stJson = WriteStatus(sm.IndexOf("invalid_grant", StringComparison.OrdinalIgnoreCase) >= 0 ? "실패: 다시 연결 필요" : "실패: 저장 오류");
                    }
                    finally
                    {
                        _apiBusy = false;
                    }
                    PostOpDone("add", ok, stJson);
                }
            });
        }

        private void RunDeleteAsync(string uid, string start, string all, string rec)
        {
            string cleanUid = (uid ?? "").Trim();
            string cleanStart = (start ?? "").Trim();
            bool isAll = (all == "1");
            bool isRec = (rec == "1");

            if (cleanUid.Length == 0)
            {
                PostOpDone("delete", false, WriteStatus("실패: 일정 ID 없음"));
                return;
            }

            string api = "https://www.googleapis.com/calendar/v3/calendars/primary/events";
            ThreadPool.QueueUserWorkItem(delegate
            {
                lock (_apiLock)
                {
                    _apiBusy = true;
                    bool ok = false;
                    string stJson = "";
                    try
                    {
                        string token = GetCalendarAccessToken();
                        string listUri = api + "?iCalUID=" + Uri.EscapeDataString(cleanUid) + "&showDeleted=false&fields=items(id,recurrence,recurringEventId,originalStartTime,status)";
                        string listRaw = ApiRequest("GET", listUri, token, null);
                        Dictionary<string, object> listObj = _json.Deserialize<Dictionary<string, object>>(listRaw);
                        List<Dictionary<string, object>> items = ToDictList(listObj != null && listObj.ContainsKey("items") ? listObj["items"] : null);

                        if (items.Count > 0)
                        {
                            Dictionary<string, object> baseEv = null;
                            for (int i = 0; i < items.Count; i++)
                            {
                                if (string.IsNullOrEmpty(DictStr(items[i], "recurringEventId")))
                                {
                                    baseEv = items[i];
                                    break;
                                }
                            }
                            if (baseEv == null) baseEv = items[0];
                            string targetId = DictStr(baseEv, "id");

                            if (isRec)
                            {
                                DateTime st = DateTime.Parse(cleanStart);
                                string stDate = st.ToString("yyyy-MM-dd");
                                string foundOverride = "";
                                for (int i = 0; i < items.Count; i++)
                                {
                                    Dictionary<string, object> it = items[i];
                                    if (string.IsNullOrEmpty(DictStr(it, "recurringEventId"))) continue;
                                    Dictionary<string, object> ost = it.ContainsKey("originalStartTime") ? it["originalStartTime"] as Dictionary<string, object> : null;
                                    string odt = DictStr(ost, "dateTime");
                                    string od = DictStr(ost, "date");
                                    DateTime parsed;
                                    if ((!string.IsNullOrEmpty(odt) && DateTime.TryParse(odt, out parsed) && parsed == st) || od == stDate)
                                    {
                                        foundOverride = DictStr(it, "id");
                                        break;
                                    }
                                }
                                if (!string.IsNullOrEmpty(foundOverride))
                                {
                                    targetId = foundOverride;
                                }
                                else
                                {
                                    string tmin = st.AddMinutes(-1).ToString("yyyy-MM-dd'T'HH:mm:ss'+09:00'");
                                    string tmax = st.AddDays(1).ToString("yyyy-MM-dd'T'HH:mm:ss'+09:00'");
                                    string insUri = api + "/" + Uri.EscapeDataString(targetId) + "/instances?timeMin=" + Uri.EscapeDataString(tmin) + "&timeMax=" + Uri.EscapeDataString(tmax) + "&fields=items(id,originalStartTime)";
                                    string insRaw = ApiRequest("GET", insUri, token, null);
                                    Dictionary<string, object> insObj = _json.Deserialize<Dictionary<string, object>>(insRaw);
                                    List<Dictionary<string, object>> insItems = ToDictList(insObj != null && insObj.ContainsKey("items") ? insObj["items"] : null);
                                    string hitId = "";
                                    for (int i = 0; i < insItems.Count; i++)
                                    {
                                        Dictionary<string, object> ost = insItems[i].ContainsKey("originalStartTime") ? insItems[i]["originalStartTime"] as Dictionary<string, object> : null;
                                        if (isAll)
                                        {
                                            if (DictStr(ost, "date") == stDate) { hitId = DictStr(insItems[i], "id"); break; }
                                        }
                                        else
                                        {
                                            DateTime parsed;
                                            string odt = DictStr(ost, "dateTime");
                                            if (!string.IsNullOrEmpty(odt) && DateTime.TryParse(odt, out parsed) && parsed == st)
                                            {
                                                hitId = DictStr(insItems[i], "id");
                                                break;
                                            }
                                        }
                                    }
                                    if (string.IsNullOrEmpty(hitId))
                                    {
                                        _app.Log("calendar", "error delete_instance_not_found");
                                        stJson = WriteStatus("실패: 회차 찾기 실패");
                                        PostOpDone("delete", false, stJson);
                                        return;
                                    }
                                    targetId = hitId;
                                }
                            }

                            try
                            {
                                ApiRequest("DELETE", api + "/" + Uri.EscapeDataString(targetId), token, null);
                            }
                            catch (WebException wex)
                            {
                                HttpWebResponse hr = wex.Response as HttpWebResponse;
                                if (hr == null || (hr.StatusCode != HttpStatusCode.NotFound && hr.StatusCode != HttpStatusCode.Gone))
                                    throw;
                            }
                        }

                        if (File.Exists(_pendingPath))
                        {
                            List<Dictionary<string, object>> pl = ToDictList(_json.DeserializeObject(ReadTextSafe(_pendingPath)));
                            List<Dictionary<string, object>> keep = new List<Dictionary<string, object>>();
                            for (int i = 0; i < pl.Count; i++)
                            {
                                if (DictStr(pl[i], "uid") != cleanUid) keep.Add(pl[i]);
                            }
                            if (keep.Count > 0) File.WriteAllText(_pendingPath, _json.Serialize(keep), new UTF8Encoding(false));
                            else File.Delete(_pendingPath);
                        }

                        List<Dictionary<string, object>> dl = new List<Dictionary<string, object>>();
                        if (File.Exists(_deletedPath))
                        {
                            dl = ToDictList(_json.DeserializeObject(ReadTextSafe(_deletedPath)));
                        }
                        Dictionary<string, object> de = new Dictionary<string, object>();
                        de["uid"] = cleanUid;
                        de["o"] = cleanStart;
                        de["rec"] = isRec;
                        de["added"] = NowUnix();
                        dl.Add(de);
                        File.WriteAllText(_deletedPath, _json.Serialize(dl), new UTF8Encoding(false));

                        stJson = WriteStatus("삭제 완료");
                        _app.Log("calendar", "delete_ok rec=" + isRec);
                        try { FetchFeedSync(); } catch { }
                        ok = true;
                    }
                    catch (Exception ex)
                    {
                        string sm = SanitizeError(ex.Message);
                        _app.Log("calendar", "error delete: " + sm);
                        if (sm.IndexOf("invalid_grant", StringComparison.OrdinalIgnoreCase) >= 0) stJson = WriteStatus("실패: 다시 연결 필요");
                        else if (sm.IndexOf("403", StringComparison.OrdinalIgnoreCase) >= 0) stJson = WriteStatus("실패: 권한 없음");
                        else stJson = WriteStatus("실패: 삭제 오류");
                    }
                    finally
                    {
                        _apiBusy = false;
                    }
                    PostOpDone("delete", ok, stJson);
                }
            });
        }
    }
}
