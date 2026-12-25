using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

namespace GoogleCalendarWidget
{
    public abstract class SnapWidgetForm : Form
    {
        protected const int WM_NCHITTEST = 0x0084;
        protected const int WM_NCLBUTTONDOWN = 0xA1;
        protected const int WM_WINDOWPOSCHANGING = 0x0046;
        protected const int WM_ENTERSIZEMOVE = 0x0231;
        protected const int WM_EXITSIZEMOVE = 0x0232;
        protected const int SWP_NOSIZE = 0x0001;
        protected const int SWP_NOMOVE = 0x0002;
        protected const int SNAP_DIST = 10;
        protected const int HTCAPTION = 2;
        protected const int HTLEFT = 10;
        protected const int HTRIGHT = 11;
        protected const int HTBOTTOM = 15;
        protected const int HTBOTTOMLEFT = 16;
        protected const int HTBOTTOMRIGHT = 17;
        protected const int WS_EX_TOOLWINDOW = 0x00000080;

        private static readonly List<SnapWidgetForm> _allWidgets = new List<SnapWidgetForm>();

        private static readonly string[] SIBLING_TITLES = new string[] { "GoogleCalendar WebView2", "NaverWeather WebView2" };

        [StructLayout(LayoutKind.Sequential)]
        protected struct MARGINS
        {
            public int Left, Right, Top, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        protected struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        protected struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public int flags;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern int GetWindowRgnBox(IntPtr hWnd, out RECT lprc);

        [DllImport("user32.dll")]
        protected static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        protected static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("dwmapi.dll")]
        protected static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        protected bool DrawNativeCard = true;
        protected int InsetX = 2;
        protected int InsetY = 12;
        protected float CornerRadius = 16f;
        protected Color CardFillColor = Color.White;
        protected Color CardBorderColor = Color.FromArgb(255, 241, 243, 244);
        protected Color WebBgColor = Color.White;

        protected virtual int VisualInsetLeft { get { return 0; } }
        protected virtual int VisualInsetRight { get { return 0; } }
        public Rectangle VisualBounds
        {
            get
            {
                int insL = VisualInsetLeft;
                int insR = VisualInsetRight;
                return new Rectangle(this.Left + insL, this.Top, Math.Max(1, this.Width - insL - insR), this.Height);
            }
        }

        protected Panel _webHost;
        protected WebView2 _webView;
        protected int _overrideWebWidth = 0;
        protected bool _webReady = false;
        protected bool _jsReady = false;

        private bool _inSizeMove = false;
        private bool _dragStartValid = false;
        private int _dragHitTest = 0;
        private Point _dragStartMouse;
        private Rectangle _dragStartBounds;
        private List<Rectangle> _snapSiblings = null;

        public bool AllowClose { get; set; }

        protected SnapWidgetForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.BackColor = Color.Black;
            this.DoubleBuffered = true;

            _allWidgets.Add(this);
            this.Resize += OnBaseResize;
            this.Move += OnBaseMove;
            this.ResizeEnd += OnBaseResizeEnd;
            this.FormClosing += OnBaseFormClosing;
        }

        protected void InitWebViewControl()
        {
            _webView = new WebView2();
            _webView.DefaultBackgroundColor = WebBgColor;
            if (DrawNativeCard)
            {
                _webHost = new Panel();
                _webHost.BackColor = WebBgColor;
                _webHost.Controls.Add(_webView);
                this.Controls.Add(_webHost);
            }
            else
            {
                _webHost = null;
                this.Controls.Add(_webView);
            }
            LayoutWebView();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected void EnableDwmTransparency()
        {
            if (!this.IsHandleCreated) return;
            MARGINS m = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(this.Handle, ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnableDwmTransparency();
        }

        protected void LayoutWebView()
        {
            if (_webView == null) return;
            if (!DrawNativeCard || _webHost == null)
            {
                int w = Math.Max(100, this.ClientSize.Width);
                int h = Math.Max(100, this.ClientSize.Height);
                _webView.Bounds = new Rectangle(0, 0, w, h);
                return;
            }
            int hostW = Math.Max(100, this.ClientSize.Width - InsetX * 2);
            int hostH = Math.Max(100, this.ClientSize.Height - InsetY * 2);
            _webHost.Bounds = new Rectangle(InsetX, InsetY, hostW, hostH);
            int webW = (_overrideWebWidth > 0) ? Math.Max(hostW, _overrideWebWidth) : hostW;
            _webView.Bounds = new Rectangle(0, 0, webW, hostH);
        }

        private void OnBaseResize(object sender, EventArgs e)
        {
            LayoutWebView();
            this.Invalidate();
            OnBoundsLiveChanged();
        }

        private void OnBaseMove(object sender, EventArgs e)
        {
            OnBoundsLiveChanged();
        }

        private void OnBaseResizeEnd(object sender, EventArgs e)
        {
            OnBoundsCommitted();
        }

        private void OnBaseFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!AllowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                OnHiddenByUser();
                return;
            }
            OnBoundsLiveChanged();
            OnWidgetShutdown();
        }

        protected virtual void OnBoundsLiveChanged() { }
        protected virtual void OnBoundsCommitted() { }
        protected virtual void OnHiddenByUser() { }
        protected virtual void OnWidgetShutdown() { }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _allWidgets.Remove(this);
            }
            base.Dispose(disposing);
        }

        private List<Rectangle> GetSiblingRects()
        {
            List<Rectangle> list = new List<Rectangle>();
            IntPtr self = this.IsHandleCreated ? this.Handle : IntPtr.Zero;
            for (int i = 0; i < _allWidgets.Count; i++)
            {
                SnapWidgetForm w = _allWidgets[i];
                if (w == null || w == this || w.IsDisposed) continue;
                if (!w.Visible || w.WindowState == FormWindowState.Minimized) continue;
                list.Add(w.VisualBounds);
            }
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (hWnd == self || !IsWindowVisible(hWnd)) return true;
                StringBuilder sb = new StringBuilder(128);
                if (GetWindowText(hWnd, sb, 128) <= 0) return true;
                string title = sb.ToString();
                bool match = false;
                for (int i = 0; i < SIBLING_TITLES.Length; i++)
                {
                    if (title == SIBLING_TITLES[i]) { match = true; break; }
                }
                if (!match) return true;
                RECT wr;
                if (!GetWindowRect(hWnd, out wr)) return true;
                RECT rgn;
                int rgnType = GetWindowRgnBox(hWnd, out rgn);
                Rectangle rect;
                if (rgnType == 2 || rgnType == 3)
                {
                    rect = new Rectangle(wr.Left + rgn.Left, wr.Top + rgn.Top, rgn.Right - rgn.Left, rgn.Bottom - rgn.Top);
                }
                else
                {
                    rect = new Rectangle(wr.Left, wr.Top, wr.Right - wr.Left, wr.Bottom - wr.Top);
                }
                if (rect.Width > 0 && rect.Height > 0)
                {
                    bool dup = false;
                    for (int j = 0; j < list.Count; j++)
                    {
                        if (list[j] == rect) { dup = true; break; }
                    }
                    if (!dup) list.Add(rect);
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        private static void TrySnap(int candidateDelta, ref int bestDelta, ref bool hasSnap)
        {
            int abs = Math.Abs(candidateDelta);
            if (abs < SNAP_DIST && (!hasSnap || abs < Math.Abs(bestDelta)))
            {
                bestDelta = candidateDelta;
                hasSnap = true;
            }
        }

        protected void BeginNativeDrag()
        {
            Point cur = Control.MousePosition;
            IntPtr lp = (IntPtr)(int)((cur.Y << 16) | (cur.X & 0xFFFF));
            _dragHitTest = HTCAPTION;
            _dragStartValid = true;
            _dragStartMouse = cur;
            _dragStartBounds = this.Bounds;
            _snapSiblings = GetSiblingRects();
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, lp);
            _dragStartValid = false;
            _dragHitTest = 0;
            _snapSiblings = null;
        }

        protected void BeginNativeResize(string edge)
        {
            int ht = HTBOTTOM;
            if (edge == "left") ht = HTLEFT;
            else if (edge == "right") ht = HTRIGHT;
            else if (edge == "bl") ht = HTBOTTOMLEFT;
            else if (edge == "br") ht = HTBOTTOMRIGHT;
            Point cur = Control.MousePosition;
            IntPtr lp = (IntPtr)(int)((cur.Y << 16) | (cur.X & 0xFFFF));
            _dragHitTest = ht;
            _dragStartValid = true;
            _dragStartMouse = cur;
            _dragStartBounds = this.Bounds;
            _snapSiblings = GetSiblingRects();
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, (IntPtr)ht, lp);
            _dragStartValid = false;
            _dragHitTest = 0;
            _snapSiblings = null;
        }

        private void SnapWindowPos(ref WINDOWPOS wp)
        {
            bool moving = (_dragHitTest == HTCAPTION) && (wp.flags & SWP_NOMOVE) == 0;
            bool sizing = (_dragHitTest == HTLEFT || _dragHitTest == HTRIGHT || _dragHitTest == HTBOTTOM || _dragHitTest == HTBOTTOMLEFT || _dragHitTest == HTBOTTOMRIGHT) && (wp.flags & SWP_NOSIZE) == 0;
            bool bypass = (Control.ModifierKeys & (Keys.Control | Keys.Shift)) != 0;
            List<Rectangle> siblings = _snapSiblings ?? GetSiblingRects();

            if (moving)
            {
                if (_dragStartValid)
                {
                    Point cur = Control.MousePosition;
                    wp.x = _dragStartBounds.Left + (cur.X - _dragStartMouse.X);
                    wp.y = _dragStartBounds.Top + (cur.Y - _dragStartMouse.Y);
                }
                if (bypass) return;

                int insL = VisualInsetLeft;
                int insR = VisualInsetRight;
                int cx = _dragStartValid ? _dragStartBounds.Width : this.Width;
                int cy = _dragStartValid ? _dragStartBounds.Height : this.Height;
                int visX = wp.x + insL;
                int visW = Math.Max(1, cx - insL - insR);
                Rectangle wa = Screen.FromRectangle(new Rectangle(visX, wp.y, visW, Math.Max(1, cy))).WorkingArea;

                int bestDx = 0;
                bool hasX = false;
                TrySnap(wa.Left - visX, ref bestDx, ref hasX);
                TrySnap(wa.Right - (visX + visW), ref bestDx, ref hasX);
                for (int i = 0; i < siblings.Count; i++)
                {
                    Rectangle o = siblings[i];
                    if (wp.y < o.Bottom && wp.y + cy > o.Top)
                    {
                        TrySnap(o.Right - visX, ref bestDx, ref hasX);
                        TrySnap(o.Left - (visX + visW), ref bestDx, ref hasX);
                    }
                    if (wp.y <= o.Bottom && wp.y + cy >= o.Top)
                    {
                        TrySnap(o.Left - visX, ref bestDx, ref hasX);
                        TrySnap(o.Right - (visX + visW), ref bestDx, ref hasX);
                    }
                }
                if (hasX)
                {
                    visX += bestDx;
                    wp.x = visX - insL;
                }

                int bestDy = 0;
                bool hasY = false;
                TrySnap(wa.Top - wp.y, ref bestDy, ref hasY);
                TrySnap(wa.Bottom - (wp.y + cy), ref bestDy, ref hasY);
                for (int i = 0; i < siblings.Count; i++)
                {
                    Rectangle o = siblings[i];
                    if (visX < o.Right && visX + visW > o.Left)
                    {
                        TrySnap(o.Bottom - wp.y, ref bestDy, ref hasY);
                        TrySnap(o.Top - (wp.y + cy), ref bestDy, ref hasY);
                    }
                    if (visX <= o.Right && visX + visW >= o.Left)
                    {
                        TrySnap(o.Top - wp.y, ref bestDy, ref hasY);
                        TrySnap(o.Bottom - (wp.y + cy), ref bestDy, ref hasY);
                    }
                }
                if (hasY) wp.y += bestDy;

                // If vertical dock just snapped into edge contact, align X flush on the same frame
                if (hasY && !hasX)
                {
                    int alignDx = 0;
                    bool hasAlignX = false;
                    for (int i = 0; i < siblings.Count; i++)
                    {
                        Rectangle o = siblings[i];
                        if (wp.y == o.Bottom || wp.y + cy == o.Top)
                        {
                            TrySnap(o.Left - visX, ref alignDx, ref hasAlignX);
                            TrySnap(o.Right - (visX + visW), ref alignDx, ref hasAlignX);
                        }
                    }
                    if (hasAlignX)
                    {
                        visX += alignDx;
                        wp.x = visX - insL;
                    }
                }
            }
            else if (sizing)
            {
                int minW = this.MinimumSize.Width;
                int minH = this.MinimumSize.Height;
                bool sizeLeft = (_dragHitTest == HTLEFT || _dragHitTest == HTBOTTOMLEFT);
                bool sizeRight = (_dragHitTest == HTRIGHT || _dragHitTest == HTBOTTOMRIGHT);
                bool sizeY = (_dragHitTest == HTBOTTOM || _dragHitTest == HTBOTTOMRIGHT || _dragHitTest == HTBOTTOMLEFT);
                int rightEdge = _dragStartValid ? _dragStartBounds.Right : (wp.x + wp.cx);

                if (_dragStartValid)
                {
                    Point cur = Control.MousePosition;
                    if (sizeLeft)
                    {
                        int newCx = Math.Max(minW, _dragStartBounds.Width - (cur.X - _dragStartMouse.X));
                        wp.cx = newCx;
                        wp.x = rightEdge - newCx;
                    }
                    else if (sizeRight)
                    {
                        wp.cx = Math.Max(minW, _dragStartBounds.Width + (cur.X - _dragStartMouse.X));
                    }
                    if (sizeY) wp.cy = Math.Max(minH, _dragStartBounds.Height + (cur.Y - _dragStartMouse.Y));
                }
                if (bypass) return;

                int insL = VisualInsetLeft;
                int insR = VisualInsetRight;
                int visX = wp.x + insL;
                int right = wp.x + wp.cx - insR;
                int bottom = wp.y + wp.cy;
                Rectangle wa = Screen.FromRectangle(new Rectangle(visX, wp.y, Math.Max(1, right - visX), Math.Max(1, wp.cy))).WorkingArea;

                if (sizeLeft)
                {
                    int dx = 0;
                    bool hasX = false;
                    TrySnap(wa.Left - visX, ref dx, ref hasX);
                    for (int i = 0; i < siblings.Count; i++)
                    {
                        Rectangle o = siblings[i];
                        if (wp.y < o.Bottom && bottom > o.Top)
                        {
                            TrySnap(o.Right - visX, ref dx, ref hasX);
                        }
                        if (wp.y <= o.Bottom && bottom >= o.Top)
                        {
                            TrySnap(o.Left - visX, ref dx, ref hasX);
                        }
                    }
                    if (hasX && wp.cx - dx >= minW)
                    {
                        wp.x += dx;
                        wp.cx -= dx;
                        visX = wp.x + insL;
                    }
                }
                else if (sizeRight)
                {
                    int dx = 0;
                    bool hasX = false;
                    TrySnap(wa.Right - right, ref dx, ref hasX);
                    for (int i = 0; i < siblings.Count; i++)
                    {
                        Rectangle o = siblings[i];
                        if (wp.y < o.Bottom && bottom > o.Top)
                        {
                            TrySnap(o.Left - right, ref dx, ref hasX);
                        }
                        if (wp.y <= o.Bottom && bottom >= o.Top)
                        {
                            TrySnap(o.Right - right, ref dx, ref hasX);
                        }
                    }
                    if (hasX && wp.cx + dx >= minW) wp.cx += dx;
                }

                if (sizeY)
                {
                    int dy = 0;
                    bool hasY = false;
                    int newRight = wp.x + wp.cx - insR;
                    TrySnap(wa.Bottom - bottom, ref dy, ref hasY);
                    for (int i = 0; i < siblings.Count; i++)
                    {
                        Rectangle o = siblings[i];
                        if (visX < o.Right && newRight > o.Left)
                        {
                            TrySnap(o.Top - bottom, ref dy, ref hasY);
                        }
                        if (visX <= o.Right && newRight >= o.Left)
                        {
                            TrySnap(o.Bottom - bottom, ref dy, ref hasY);
                        }
                    }
                    if (hasY && wp.cy + dy >= minH) wp.cy += dy;
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCLBUTTONDOWN)
            {
                _dragHitTest = m.WParam.ToInt32();
                _dragStartValid = true;
                _dragStartMouse = Control.MousePosition;
                _dragStartBounds = this.Bounds;
                _snapSiblings = GetSiblingRects();
            }
            if (m.Msg == WM_ENTERSIZEMOVE)
            {
                _inSizeMove = true;
                if (!_dragStartValid)
                {
                    _dragStartValid = (_dragHitTest != 0) || ((Control.MouseButtons & MouseButtons.Left) != 0);
                    _dragStartMouse = Control.MousePosition;
                    _dragStartBounds = this.Bounds;
                    _snapSiblings = GetSiblingRects();
                }
                base.WndProc(ref m);
                return;
            }
            if (m.Msg == WM_EXITSIZEMOVE)
            {
                _inSizeMove = false;
                _dragStartValid = false;
                _dragHitTest = 0;
                _snapSiblings = null;
                base.WndProc(ref m);
                return;
            }
            if (m.Msg == WM_WINDOWPOSCHANGING && _inSizeMove && m.LParam != IntPtr.Zero)
            {
                WINDOWPOS wp = (WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(WINDOWPOS));
                SnapWindowPos(ref wp);
                Marshal.StructureToPtr(wp, m.LParam, true);
                base.WndProc(ref m);
                return;
            }
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                int lp = m.LParam.ToInt32();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                Point pt = this.PointToClient(new Point(sx, sy));
                int visLeft = VisualInsetLeft;
                int visRight = this.ClientSize.Width - VisualInsetRight;
                if (pt.X < visLeft || pt.X > visRight) return;
                if (pt.X <= visLeft + 14 && pt.Y >= this.ClientSize.Height - 14)
                {
                    m.Result = (IntPtr)HTBOTTOMLEFT;
                    return;
                }
                if (pt.X >= visRight - 14 && pt.Y >= this.ClientSize.Height - 14)
                {
                    m.Result = (IntPtr)HTBOTTOMRIGHT;
                    return;
                }
                if (pt.Y >= this.ClientSize.Height - 10)
                {
                    m.Result = (IntPtr)HTBOTTOM;
                    return;
                }
                if (pt.X <= visLeft + 6)
                {
                    m.Result = (IntPtr)HTLEFT;
                    return;
                }
                if (pt.X >= visRight - 6)
                {
                    m.Result = (IntPtr)HTRIGHT;
                    return;
                }
                if (InsetY > 0 && pt.Y <= InsetY)
                {
                    m.Result = (IntPtr)HTCAPTION;
                    return;
                }
                return;
            }
            base.WndProc(ref m);
        }

        private static GraphicsPath CreateRoundedRectPath(float x, float y, float w, float h, float r)
        {
            GraphicsPath path = new GraphicsPath();
            float d = r * 2f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            e.Graphics.Clear(Color.FromArgb(0, 0, 0, 0));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.Clear(Color.FromArgb(0, 0, 0, 0));

            if (!DrawNativeCard) return;

            g.CompositingMode = CompositingMode.SourceOver;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float w = this.ClientSize.Width - 1f;
            float h = this.ClientSize.Height - 1f;
            if (w <= 4f || h <= 4f) return;

            using (GraphicsPath path = CreateRoundedRectPath(0.5f, 0.5f, w, h, CornerRadius))
            using (SolidBrush fill = new SolidBrush(CardFillColor))
            using (Pen border = new Pen(CardBorderColor, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
        }
    }
}
