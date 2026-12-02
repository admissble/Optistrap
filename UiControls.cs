using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptiStrap {
    public static class Theme {
        // Refreshed obsidian / graphite / alabaster palette with subtle status accents
        public static readonly Color BgWindow    = Color.FromArgb(11, 11, 14);
        public static readonly Color BgSidebar   = Color.FromArgb(13, 13, 17);
        public static readonly Color BgCard      = Color.FromArgb(21, 21, 26);
        public static readonly Color BgCardBot   = Color.FromArgb(17, 17, 21);
        public static readonly Color BgControl   = Color.FromArgb(29, 29, 36);
        public static readonly Color BgInput     = Color.FromArgb(15, 15, 19);
        public static readonly Color BgHover     = Color.FromArgb(42, 42, 51);
        public static readonly Color Border      = Color.FromArgb(37, 37, 46);
        public static readonly Color BorderFocus = Color.FromArgb(92, 92, 110);
        public static readonly Color Divider     = Color.FromArgb(30, 30, 38);
        public static readonly Color TextMain    = Color.FromArgb(245, 245, 248);
        public static readonly Color TextSub     = Color.FromArgb(146, 146, 158);
        public static readonly Color TextMuted   = Color.FromArgb(96, 96, 108);
        public static readonly Color Accent      = Color.FromArgb(255, 255, 255);
        public static readonly Color AccentHot   = Color.FromArgb(230, 230, 238);
        public static readonly Color AccentText  = Color.FromArgb(11, 11, 14);
        public static readonly Color AccentDim   = Color.FromArgb(30, 30, 38);
        public static readonly Color SwitchOff   = Color.FromArgb(40, 40, 49);
        public static readonly Color DangerHover = Color.FromArgb(52, 36, 40);
        public static readonly Color StatusGreen = Color.FromArgb(52, 211, 153);
        public static readonly Color StatusAmber = Color.FromArgb(251, 191, 36);
        public static readonly Color StatusBlue  = Color.FromArgb(96, 165, 250);

        static Image _cachedLogo;

        public static Image LoadEmbeddedLogo() {
            if (_cachedLogo != null) return _cachedLogo;
            try {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("OptiStrap.logo.png")) {
                    if (s != null) {
                        using (var tmp = Image.FromStream(s)) {
                            _cachedLogo = new Bitmap(tmp);
                        }
                    }
                }
            } catch { }
            return _cachedLogo;
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius) {
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0f) d = 1f;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        public static void TryApplyRoundedWindow(IntPtr hwnd) {
            try {
                int pref = 2; // DWMWCP_ROUND (Windows 11)
                DwmSetWindowAttribute(hwnd, 33, ref pref, sizeof(int));
            } catch { }
        }

        public static void ApplyDarkScrollbars(IntPtr hwnd) {
            try {
                SetWindowTheme(hwnd, "DarkMode_Explorer", null);
            } catch { }
        }
    }

    public sealed class RoundedCard : Panel {
        public int CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }

        public RoundedCard() {
            CornerRadius = 20;
            FillColor = Theme.BgCard;
            BorderColor = Theme.Border;
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, CornerRadius))
            using (var br = new LinearGradientBrush(
                new RectangleF(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
                FillColor,
                FillColor == Theme.BgCard ? Theme.BgCardBot : FillColor,
                LinearGradientMode.Vertical))
            using (var pen = new Pen(BorderColor, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
        }
    }

    public sealed class StatusPill : Control {
        Color _dotColor = Theme.StatusBlue;
        public Color DotColor {
            get { return _dotColor; }
            set { _dotColor = value; Invalidate(); }
        }

        public StatusPill() {
            Size = new Size(150, 26);
            Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, Height / 2f))
            using (var br = new SolidBrush(Theme.BgControl))
            using (var pen = new Pen(Theme.Border, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            using (var dotBr = new SolidBrush(_dotColor)) {
                g.FillEllipse(dotBr, 10f, (Height - 7f) / 2f, 7f, 7f);
            }
            using (var txtBr = new SolidBrush(Theme.TextMain))
            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter }) {
                g.DrawString(Text, Font, txtBr, new RectangleF(22f, 0f, Width - 30f, Height), sf);
            }
        }
    }

    public sealed class PillSwitch : Control {
        bool _checked;
        float _anim;
        bool _hover;
        readonly Timer _timer;

        public event EventHandler CheckedChanged;

        public bool Checked {
            get { return _checked; }
            set {
                if (_checked == value) return;
                _checked = value;
                _timer.Start();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                Invalidate();
            }
        }

        public void SetCheckedImmediate(bool value) {
            _checked = value;
            _anim = value ? 1f : 0f;
            _timer.Stop();
            Invalidate();
        }

        public PillSwitch() {
            Size = new Size(46, 25);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;

            _timer = new Timer { Interval = 15 };
            _timer.Tick += (s, e) => {
                float target = _checked ? 1f : 0f;
                float diff = target - _anim;
                if (Math.Abs(diff) < 0.04f) {
                    _anim = target;
                    _timer.Stop();
                } else {
                    _anim += diff * 0.34f;
                }
                Invalidate();
            };
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        static Color Lerp(Color a, Color b, float t) {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var trackRect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            Color offCol = _hover ? Color.FromArgb(52, 52, 64) : Theme.SwitchOff;
            Color onCol = _hover ? Theme.AccentHot : Theme.Accent;
            Color fill = Enabled ? Lerp(offCol, onCol, _anim) : Color.FromArgb(30, 30, 36);

            using (var path = Theme.RoundedRect(trackRect, trackRect.Height / 2f))
            using (var br = new SolidBrush(fill)) {
                g.FillPath(br, path);
            }

            float pad = 3.5f;
            float thumbD = trackRect.Height - pad * 2f;
            float x = trackRect.X + pad + (trackRect.Width - thumbD - pad * 2f) * _anim;
            var thumbRect = new RectangleF(x, trackRect.Y + pad, thumbD, thumbD);
            Color thumbCol = Enabled
                ? Lerp(Color.FromArgb(156, 156, 168), Theme.AccentText, _anim)
                : Color.FromArgb(80, 80, 90);
            using (var br = new SolidBrush(thumbCol)) {
                g.FillEllipse(br, thumbRect);
            }
        }

        protected override void Dispose(bool disposing) {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    public enum PillButtonStyle { Primary, Secondary, Ghost, DangerGhost }

    public sealed class PillButton : Control {
        bool _hover;
        bool _down;
        public PillButtonStyle Style { get; set; }
        public int CornerRadius { get; set; }

        public PillButton() {
            Style = PillButtonStyle.Secondary;
            CornerRadius = 17;
            Size = new Size(120, 34);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg, fg, border = Color.Transparent;
            if (Style == PillButtonStyle.Primary) {
                bg = _down ? Color.FromArgb(204, 204, 214) : (_hover ? Theme.AccentHot : Theme.Accent);
                fg = Theme.AccentText;
            } else if (Style == PillButtonStyle.Secondary) {
                bg = _down ? Theme.BgControl : (_hover ? Theme.BgHover : Theme.BgControl);
                fg = Theme.TextMain;
                border = Theme.Border;
            } else if (Style == PillButtonStyle.DangerGhost) {
                bg = _hover ? Theme.DangerHover : Color.Transparent;
                fg = _hover ? Theme.TextMain : Theme.TextMuted;
            } else {
                bg = _hover ? Theme.BgHover : Color.Transparent;
                fg = _hover ? Theme.TextMain : Theme.TextMuted;
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, CornerRadius)) {
                if (bg != Color.Transparent) {
                    using (var br = new SolidBrush(bg)) g.FillPath(br, path);
                }
                if (border != Color.Transparent) {
                    using (var pen = new Pen(border, 1f)) g.DrawPath(pen, path);
                }
            }

            using (var br = new SolidBrush(fg))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
                g.DrawString(Text, Font, br, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    public sealed class PillSegment : Control {
        string[] _items = new string[0];
        int _selected;
        int _hoverIdx = -1;

        public event EventHandler SelectedIndexChanged;

        public string[] Items {
            get { return _items; }
            set { _items = value ?? new string[0]; Invalidate(); }
        }

        public int SelectedIndex {
            get { return _selected; }
            set {
                int clamped = Math.Max(0, Math.Min(_items.Length - 1, value));
                if (_selected == clamped) return;
                _selected = clamped;
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                Invalidate();
            }
        }

        public string SelectedItem {
            get { return (_selected >= 0 && _selected < _items.Length) ? _items[_selected] : ""; }
        }

        public PillSegment() {
            Size = new Size(216, 32);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        int HitTest(int x) {
            if (_items.Length == 0) return -1;
            int idx = (int)(x / ((float)Width / _items.Length));
            return Math.Max(0, Math.Min(_items.Length - 1, idx));
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            int h = HitTest(e.X);
            if (h != _hoverIdx) { _hoverIdx = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverIdx = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) {
            int idx = HitTest(e.X);
            if (idx >= 0) SelectedIndex = idx;
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(outer, Height / 2f))
            using (var br = new SolidBrush(Theme.BgControl))
            using (var pen = new Pen(Theme.Border, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            if (_items.Length == 0) return;
            float segW = (Width - 6f) / _items.Length;
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
                for (int i = 0; i < _items.Length; i++) {
                    var r = new RectangleF(3f + i * segW, 3f, segW, Height - 6f);
                    if (i == _selected) {
                        using (var path = Theme.RoundedRect(r, r.Height / 2f))
                        using (var br = new SolidBrush(Theme.Accent)) {
                            g.FillPath(br, path);
                        }
                        using (var br = new SolidBrush(Theme.AccentText)) {
                            g.DrawString(_items[i], Font, br, r, sf);
                        }
                    } else {
                        if (i == _hoverIdx) {
                            using (var path = Theme.RoundedRect(r, r.Height / 2f))
                            using (var br = new SolidBrush(Theme.BgHover)) {
                                g.FillPath(br, path);
                            }
                        }
                        using (var br = new SolidBrush(i == _hoverIdx ? Theme.TextMain : Theme.TextSub)) {
                            g.DrawString(_items[i], Font, br, r, sf);
                        }
                    }
                }
            }
        }
    }

    public sealed class PillStepper : Control {
        int _value;
        int _min = 0;
        int _max = 100;
        int _step = 1;
        string _suffix = "";
        int _hoverPart;

        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; Value = _value; } }
        public int Maximum { get { return _max; } set { _max = value; Value = _value; } }
        public int Step { get { return _step; } set { _step = Math.Max(1, value); } }
        public string Suffix { get { return _suffix; } set { _suffix = value ?? ""; Invalidate(); } }

        public int Value {
            get { return _value; }
            set {
                int c = Math.Max(_min, Math.Min(_max, value));
                if (_value == c) { Invalidate(); return; }
                _value = c;
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                Invalidate();
            }
        }

        public PillStepper() {
            Size = new Size(132, 32);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        int HitPart(int x) {
            if (x < 30) return 1;
            if (x > Width - 30) return 2;
            return 0;
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            int p = HitPart(e.X);
            if (p != _hoverPart) { _hoverPart = p; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverPart = 0; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e) {
            if (!Enabled) return;
            int p = HitPart(e.X);
            if (p == 1) Value -= _step;
            else if (p == 2) Value += _step;
            base.OnMouseClick(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e) {
            if (!Enabled) return;
            Value += (e.Delta > 0 ? _step : -_step);
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(outer, Height / 2f))
            using (var br = new SolidBrush(Theme.BgControl))
            using (var pen = new Pen(Theme.Border, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            var minusR = new RectangleF(3f, 3f, 26f, Height - 6f);
            var plusR = new RectangleF(Width - 29f, 3f, 26f, Height - 6f);
            if (Enabled && _hoverPart == 1) {
                using (var br = new SolidBrush(Theme.BgHover)) g.FillEllipse(br, minusR);
            }
            if (Enabled && _hoverPart == 2) {
                using (var br = new SolidBrush(Theme.BgHover)) g.FillEllipse(br, plusR);
            }

            Color fg = Enabled ? Theme.TextMain : Theme.TextMuted;
            Color btnFg = Enabled ? Theme.TextSub : Theme.TextMuted;
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var brBtn = new SolidBrush(btnFg))
            using (var brVal = new SolidBrush(fg)) {
                g.DrawString("−", Font, brBtn, minusR, sf);
                g.DrawString("+", Font, brBtn, plusR, sf);
                g.DrawString(_value + _suffix, Font, brVal, new RectangleF(28, 0, Width - 56, Height), sf);
            }
        }
    }

    public sealed class RoundedComboBox : Control {
        string[] _items = new string[0];
        int _selected;
        bool _hover;

        public event EventHandler SelectedIndexChanged;

        public string[] Items {
            get { return _items; }
            set { _items = value ?? new string[0]; Invalidate(); }
        }

        public int SelectedIndex {
            get { return _selected; }
            set {
                int clamped = Math.Max(0, Math.Min(_items.Length - 1, value));
                if (_selected == clamped) { Invalidate(); return; }
                _selected = clamped;
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                Invalidate();
            }
        }

        public string SelectedItem {
            get { return (_selected >= 0 && _selected < _items.Length) ? _items[_selected] : ""; }
            set {
                for (int i = 0; i < _items.Length; i++) {
                    if (string.Equals(_items[i], value, StringComparison.OrdinalIgnoreCase)) {
                        SelectedIndex = i;
                        return;
                    }
                }
            }
        }

        public RoundedComboBox() {
            Size = new Size(196, 32);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e) {
            base.OnMouseClick(e);
            if (_items.Length == 0) return;
            ShowPopup();
        }

        void ShowPopup() {
            var popup = new RoundedComboPopup(_items, _selected, Width);
            Point screenPt = PointToScreen(new Point(0, Height + 4));
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            if (screenPt.Y + popup.Height > wa.Bottom) {
                screenPt.Y = PointToScreen(Point.Empty).Y - popup.Height - 4;
            }
            popup.Location = screenPt;
            popup.ItemPicked += (idx) => {
                SelectedIndex = idx;
            };
            popup.Show(FindForm());
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, Height / 2f))
            using (var br = new SolidBrush(_hover ? Theme.BgHover : Theme.BgControl))
            using (var pen = new Pen(_hover ? Theme.BorderFocus : Theme.Border, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            using (var br = new SolidBrush(Theme.TextMain))
            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter }) {
                g.DrawString(SelectedItem, Font, br, new RectangleF(14f, 0f, Width - 38f, Height), sf);
            }

            // Chevron
            float cx = Width - 18f;
            float cy = Height / 2f - 1.5f;
            using (var pen = new Pen(Theme.TextSub, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
                g.DrawLines(pen, new[] {
                    new PointF(cx - 4f, cy),
                    new PointF(cx, cy + 4f),
                    new PointF(cx + 4f, cy)
                });
            }
        }
    }

    sealed class RoundedComboPopup : Form {
        readonly string[] _items;
        readonly int _selected;
        int _hoverIdx = -1;
        const int RowH = 30;
        readonly Panel _listPanel;

        public event Action<int> ItemPicked;

        public RoundedComboPopup(string[] items, int selected, int width) {
            _items = items;
            _selected = selected;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.BgCard;
            int visRows = Math.Min(9, Math.Max(1, items.Length));
            Size = new Size(Math.Max(180, width), visRows * RowH + 12);

            _listPanel = new Panel {
                Dock = DockStyle.Fill,
                AutoScroll = items.Length > 9,
                BackColor = Theme.BgCard,
                Padding = new Padding(4)
            };
            _listPanel.HandleCreated += (s, e) => Theme.ApplyDarkScrollbars(_listPanel.Handle);
            _listPanel.AutoScrollMinSize = new Size(0, items.Length * RowH + 8);
            _listPanel.Paint += OnListPaint;
            _listPanel.MouseMove += (s, e) => {
                int y = e.Y - _listPanel.AutoScrollPosition.Y - 4;
                int idx = y / RowH;
                if (idx < 0 || idx >= _items.Length) idx = -1;
                if (idx != _hoverIdx) { _hoverIdx = idx; _listPanel.Invalidate(); }
            };
            _listPanel.MouseClick += (s, e) => {
                int y = e.Y - _listPanel.AutoScrollPosition.Y - 4;
                int idx = y / RowH;
                if (idx >= 0 && idx < _items.Length) {
                    if (ItemPicked != null) ItemPicked(idx);
                    Close();
                }
            };
            Controls.Add(_listPanel);
            Deactivate += (s, e) => Close();
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Theme.TryApplyRoundedWindow(Handle);
        }

        void OnListPaint(object sender, PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int scrollY = _listPanel.AutoScrollPosition.Y;

            using (var font = new Font("Segoe UI", 8.8f, FontStyle.Regular))
            using (var fontBold = new Font("Segoe UI", 8.8f, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
                for (int i = 0; i < _items.Length; i++) {
                    var r = new RectangleF(6f, 4f + i * RowH + scrollY, _listPanel.ClientSize.Width - 12f, RowH - 2f);
                    if (i == _selected) {
                        using (var path = Theme.RoundedRect(r, 12f))
                        using (var br = new SolidBrush(Theme.Accent)) {
                            g.FillPath(br, path);
                        }
                        using (var br = new SolidBrush(Theme.AccentText)) {
                            g.DrawString(_items[i], fontBold, br, new RectangleF(r.X + 10, r.Y, r.Width - 16, r.Height), sf);
                        }
                    } else {
                        if (i == _hoverIdx) {
                            using (var path = Theme.RoundedRect(r, 12f))
                            using (var br = new SolidBrush(Theme.BgHover)) {
                                g.FillPath(br, path);
                            }
                        }
                        using (var br = new SolidBrush(i == _hoverIdx ? Theme.TextMain : Theme.TextSub)) {
                            g.DrawString(_items[i], font, br, new RectangleF(r.X + 10, r.Y, r.Width - 16, r.Height), sf);
                        }
                    }
                }
            }

            using (var pen = new Pen(Theme.Border, 1f)) {
                g.DrawRectangle(pen, 0, 0, _listPanel.Width - 1, _listPanel.Height - 1);
            }
        }
    }

    public sealed class SidebarNavItem : Control {
        bool _active;
        bool _hover;
        public int IconKind { get; set; } // 0=bolt, 1=sliders, 2=globe, 3=code, 4=download

        public bool Active {
            get { return _active; }
            set { _active = value; Invalidate(); }
        }

        public SidebarNavItem() {
            Size = new Size(188, 38);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.3f, FontStyle.Regular);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            if (_active) {
                using (var path = Theme.RoundedRect(rect, Height / 2f))
                using (var br = new SolidBrush(Theme.AccentDim))
                using (var pen = new Pen(Theme.Border, 1f)) {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }
                using (var pill = Theme.RoundedRect(new RectangleF(8f, 10f, 3.5f, Height - 20f), 1.75f))
                using (var br = new SolidBrush(Theme.Accent)) {
                    g.FillPath(br, pill);
                }
            } else if (_hover) {
                using (var path = Theme.RoundedRect(rect, Height / 2f))
                using (var br = new SolidBrush(Color.FromArgb(22, 22, 27))) {
                    g.FillPath(br, path);
                }
            }

            Color iconCol = _active ? Theme.Accent : (_hover ? Theme.TextMain : Theme.TextMuted);
            Color textCol = _active ? Theme.TextMain : (_hover ? Theme.TextMain : Theme.TextSub);
            DrawIcon(g, iconCol, 22, Height / 2);

            using (var font = new Font("Segoe UI", 9.3f, _active ? FontStyle.Bold : FontStyle.Regular))
            using (var br = new SolidBrush(textCol))
            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
                g.DrawString(Text, font, br, new RectangleF(46, 0, Width - 52, Height), sf);
            }
        }

        void DrawIcon(Graphics g, Color c, int cx, int cy) {
            using (var pen = new Pen(c, 1.55f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
                if (IconKind == 0) {
                    g.DrawLines(pen, new[] {
                        new PointF(cx + 5, cy - 6.5f),
                        new PointF(cx - 1, cy),
                        new PointF(cx + 4, cy),
                        new PointF(cx, cy + 6.5f)
                    });
                } else if (IconKind == 1) {
                    g.DrawLine(pen, cx - 2, cy - 5, cx + 10, cy - 5);
                    g.DrawLine(pen, cx - 2, cy, cx + 10, cy);
                    g.DrawLine(pen, cx - 2, cy + 5, cx + 10, cy + 5);
                    using (var br = new SolidBrush(c)) {
                        g.FillEllipse(br, cx + 1, cy - 7, 4, 4);
                        g.FillEllipse(br, cx + 5, cy - 2, 4, 4);
                        g.FillEllipse(br, cx, cy + 3, 4, 4);
                    }
                } else if (IconKind == 2) {
                    // Globe icon for Server Region
                    g.DrawEllipse(pen, cx - 2, cy - 6, 12, 12);
                    g.DrawEllipse(pen, cx + 1, cy - 6, 6, 12);
                    g.DrawLine(pen, cx - 2, cy, cx + 10, cy);
                } else if (IconKind == 3) {
                    g.DrawLines(pen, new[] { new PointF(cx + 2, cy - 5), new PointF(cx - 2, cy), new PointF(cx + 2, cy + 5) });
                    g.DrawLines(pen, new[] { new PointF(cx + 7, cy - 5), new PointF(cx + 11, cy), new PointF(cx + 7, cy + 5) });
                } else {
                    g.DrawLine(pen, cx + 4, cy - 6, cx + 4, cy + 2);
                    g.DrawLines(pen, new[] { new PointF(cx + 1, cy - 1), new PointF(cx + 4, cy + 2), new PointF(cx + 7, cy - 1) });
                    g.DrawLines(pen, new[] { new PointF(cx - 1, cy + 3), new PointF(cx - 1, cy + 6), new PointF(cx + 9, cy + 6), new PointF(cx + 9, cy + 3) });
                }
            }
        }
    }

    public sealed class RoundedTextBox : Panel {
        public readonly TextBox Inner;
        bool _focused;

        public RoundedTextBox(bool readOnly, bool monospace, bool singleLine = false, bool masked = false) {
            Padding = singleLine ? new Padding(14, 7, 14, 6) : new Padding(14, 10, 14, 10);
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);

            Inner = new TextBox {
                Dock = DockStyle.Fill,
                Multiline = !singleLine,
                ReadOnly = readOnly,
                UseSystemPasswordChar = masked,
                BorderStyle = BorderStyle.None,
                ScrollBars = (!singleLine && readOnly) ? ScrollBars.Vertical : ScrollBars.None,
                BackColor = Theme.BgInput,
                ForeColor = readOnly ? Theme.TextSub : Theme.TextMain,
                Font = monospace ? new Font("Consolas", 9f) : new Font("Segoe UI", 9.2f)
            };
            Inner.HandleCreated += (s, e) => Theme.ApplyDarkScrollbars(Inner.Handle);
            Inner.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            Inner.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            Controls.Add(Inner);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, 15f))
            using (var br = new SolidBrush(Theme.BgInput))
            using (var pen = new Pen(_focused ? Theme.BorderFocus : Theme.Border, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
        }
    }

    public sealed class PillProgressBar : Control {
        int _val;
        public int Value {
            get { return _val; }
            set { _val = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public PillProgressBar() {
            Size = new Size(360, 8);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var outer = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var path = Theme.RoundedRect(outer, Height / 2f))
            using (var br = new SolidBrush(Theme.BgControl)) {
                g.FillPath(br, path);
            }
            if (_val > 0) {
                float w = Math.Max(Height, (Width - 1) * (_val / 100f));
                using (var path = Theme.RoundedRect(new RectangleF(0, 0, w, Height - 1), Height / 2f))
                using (var br = new SolidBrush(Theme.Accent)) {
                    g.FillPath(br, path);
                }
            }
        }
    }

    public sealed class RegionOverlayForm : Form {
        readonly string _text;
        readonly Color _dotColor;
        readonly System.Windows.Forms.Timer _lifeTimer;

        public RegionOverlayForm(string text, Color dotColor) {
            _text = text;
            _dotColor = dotColor;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.BgCard;
            Size = new Size(310, 42);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 20, wa.Top + 20);

            _lifeTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            _lifeTimer.Tick += (s, e) => {
                _lifeTimer.Stop();
                Close();
            };
        }

        protected override CreateParams CreateParams {
            get {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80 | 0x20 | 0x08000000; // WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Theme.TryApplyRoundedWindow(Handle);
            _lifeTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.RoundedRect(rect, 20f))
            using (var br = new SolidBrush(Theme.BgCard))
            using (var pen = new Pen(Theme.BorderFocus, 1f)) {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            using (var dotBr = new SolidBrush(_dotColor)) {
                g.FillEllipse(dotBr, 16f, (Height - 8f) / 2f, 8f, 8f);
            }
            using (var font = new Font("Segoe UI", 9.2f, FontStyle.Bold))
            using (var br = new SolidBrush(Theme.TextMain))
            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter }) {
                g.DrawString(_text, font, br, new RectangleF(32f, 0f, Width - 44f, Height), sf);
            }
        }

        protected override void Dispose(bool disposing) {
            if (disposing) _lifeTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    public sealed class StartupIntroForm : Form {
        readonly Timer _animTimer;
        int _tick;
        const int TotalTicks = 145; // ~1.74s at 12ms

        public StartupIntroForm() {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            Size = new Size(348, 182);
            BackColor = Theme.BgWindow;
            Opacity = 0.0;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { }

            _animTimer = new Timer { Interval = 12 };
            _animTimer.Tick += (s, e) => {
                _tick++;
                float t = (float)_tick / TotalTicks;
                if (t < 0.16f) {
                    Opacity = EaseOutQuint(t / 0.16f);
                } else if (t > 0.84f) {
                    Opacity = Math.Max(0.0, EaseOutQuint((1f - t) / 0.16f));
                } else {
                    Opacity = 1.0;
                }
                Invalidate();
                if (_tick >= TotalTicks) {
                    _animTimer.Stop();
                    Close();
                }
            };

            Click += (s, e) => { _animTimer.Stop(); Close(); };
            KeyDown += (s, e) => { _animTimer.Stop(); Close(); };
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Theme.TryApplyRoundedWindow(Handle);
            _animTimer.Start();
        }

        static float EaseOutQuint(float x) {
            float inv = 1f - Math.Max(0f, Math.Min(1f, x));
            return 1f - inv * inv * inv * inv * inv;
        }

        static float EaseInOutSine(float x) {
            float c = Math.Max(0f, Math.Min(1f, x));
            return (float)(-(Math.Cos(Math.PI * c) - 1.0) / 2.0);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float p = Math.Min(1f, (float)_tick / TotalTicks);
            float introEase = EaseOutQuint(Math.Min(1f, p * 2.1f));

            // Deep obsidian surface with subtle vertical depth
            var cardRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var cardPath = Theme.RoundedRect(cardRect, 22f)) {
                using (var br = new LinearGradientBrush(
                    new RectangleF(0, 0, Width, Height),
                    Color.FromArgb(21, 21, 27),
                    Color.FromArgb(10, 10, 13),
                    LinearGradientMode.Vertical)) {
                    g.FillPath(br, cardPath);
                }

                // Clip interior effects cleanly to the rounded card
                Region prevClip = g.Clip;
                g.SetClip(cardPath);

                // Diagonal glass shimmer sweep across the card (p: 0.18 -> 0.72)
                if (p > 0.14f && p < 0.78f) {
                    float sp = EaseInOutSine((p - 0.14f) / 0.64f);
                    float sweepX = -140f + sp * (Width + 280f);
                    var sweepRect = new RectangleF(sweepX - 70f, -20f, 140f, Height + 40f);
                    using (var sweepBr = new LinearGradientBrush(
                        sweepRect,
                        Color.Transparent,
                        Color.Transparent,
                        25f)) {
                        var cb = new ColorBlend(3);
                        cb.Colors = new[] {
                            Color.FromArgb(0, 255, 255, 255),
                            Color.FromArgb(24, 255, 255, 255),
                            Color.FromArgb(0, 255, 255, 255)
                        };
                        cb.Positions = new[] { 0f, 0.5f, 1f };
                        sweepBr.InterpolationColors = cb;
                        g.FillRectangle(sweepBr, sweepRect);
                    }
                }

                // Soft breathing ambient halo behind logo
                float cx = Width / 2f;
                float cy = 60f;
                float breath = 0.85f + 0.15f * (float)Math.Sin(p * Math.PI * 2f);
                using (var glowPath = new GraphicsPath()) {
                    glowPath.AddEllipse(cx - 64f, cy - 64f, 128f, 128f);
                    using (var pgb = new PathGradientBrush(glowPath)) {
                        pgb.CenterColor = Color.FromArgb((int)(28 * introEase * breath), 255, 255, 255);
                        pgb.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillEllipse(pgb, cx - 64f, cy - 64f, 128f, 128f);
                    }
                }

                // Subtle expanding pulse ring around the emblem (p: 0.15 -> 0.65)
                if (p > 0.12f && p < 0.68f) {
                    float rp = EaseOutQuint((p - 0.12f) / 0.56f);
                    float pulseSz = 46f + rp * 34f;
                    int pulseAlpha = (int)(110 * (1f - rp));
                    var pulseRect = new RectangleF(cx - pulseSz / 2f, cy - pulseSz / 2f, pulseSz, pulseSz);
                    using (var pPath = Theme.RoundedRect(pulseRect, 14f + rp * 10f))
                    using (var pPen = new Pen(Color.FromArgb(pulseAlpha, 220, 225, 240), 1.2f)) {
                        g.DrawPath(pPen, pPath);
                    }
                }

                g.Clip = prevClip;

                // Subtle hairline border with soft top sheen
                using (var borderBrush = new LinearGradientBrush(
                    new RectangleF(0, 0, Width, Height),
                    Color.FromArgb(80, 80, 96),
                    Theme.Border,
                    LinearGradientMode.Vertical))
                using (var pen = new Pen(borderBrush, 1f)) {
                    g.DrawPath(pen, cardPath);
                }
            }

            // Minimalist rounded emblem container + logo
            float emblemCx = Width / 2f;
            float emblemCy = 60f;
            float boxSz = 46f * (0.86f + 0.14f * introEase);
            var emblemRect = new RectangleF(emblemCx - boxSz / 2f, emblemCy - boxSz / 2f, boxSz, boxSz);
            using (var ePath = Theme.RoundedRect(emblemRect, 14f))
            using (var eBr = new SolidBrush(Color.FromArgb(24, 24, 30)))
            using (var ePen = new Pen(Color.FromArgb(58, 58, 72), 1f)) {
                g.FillPath(eBr, ePath);
                g.DrawPath(ePen, ePath);
            }

            Image logo = Theme.LoadEmbeddedLogo();
            if (logo != null) {
                float sz = 25f * (0.86f + 0.14f * introEase);
                g.DrawImage(logo, emblemCx - sz / 2f, emblemCy - sz / 2f, sz, sz);
            }

            // Staggered crisp typography
            float titleEase = EaseOutQuint(Math.Max(0f, Math.Min(1f, (p - 0.06f) * 2.2f)));
            float subEase = EaseOutQuint(Math.Max(0f, Math.Min(1f, (p - 0.16f) * 2.0f)));
            float yLiftTitle = (1f - titleEase) * 8f;
            float yLiftSub = (1f - subEase) * 6f;

            using (var fTitle = new Font("Segoe UI Semibold", 14f, FontStyle.Bold))
            using (var fSub = new Font("Segoe UI", 8.2f, FontStyle.Regular))
            using (var bMain = new SolidBrush(Color.FromArgb((int)(255 * titleEase), Theme.TextMain)))
            using (var bSub = new SolidBrush(Color.FromArgb((int)(220 * subEase), Theme.TextMuted)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
                g.DrawString("OptiStrap", fTitle, bMain, new RectangleF(0, 95 + yLiftTitle, Width, 24), sf);
                g.DrawString("OPTIMIZATION  &  REGION  SUITE", fSub, bSub, new RectangleF(0, 121 + yLiftSub, Width, 16), sf);
            }

            // Ultra-thin precision progress line with glowing leading tip
            float barW = 148f;
            float barH = 2.5f;
            float barX = (Width - barW) / 2f;
            float barY = 152f;
            using (var trackPath = Theme.RoundedRect(new RectangleF(barX, barY, barW, barH), barH / 2f))
            using (var br = new SolidBrush(Color.FromArgb(32, 32, 40))) {
                g.FillPath(br, trackPath);
            }
            float fillRatio = EaseInOutSine(Math.Min(1f, p * 1.14f));
            float fillW = Math.Max(barH, barW * fillRatio);
            using (var fillPath = Theme.RoundedRect(new RectangleF(barX, barY, fillW, barH), barH / 2f))
            using (var br = new LinearGradientBrush(
                new RectangleF(barX, barY, Math.Max(4f, fillW), barH),
                Color.FromArgb(140, 140, 158),
                Color.FromArgb(255, 255, 255),
                LinearGradientMode.Horizontal)) {
                g.FillPath(br, fillPath);
            }
            if (fillRatio > 0.04f && fillRatio < 0.98f) {
                float tipX = barX + fillW - 3f;
                using (var tipBr = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) {
                    g.FillEllipse(tipBr, tipX - 3f, barY - 2f, 6.5f, 6.5f);
                }
            }
        }

        protected override void Dispose(bool disposing) {
            if (disposing) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
