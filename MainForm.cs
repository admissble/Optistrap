using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Windows.Forms;

namespace OptiStrap {
    public sealed class MainForm : Form {
        readonly OptiStrapConfig _cfg;
        readonly SidebarNavItem[] _navItems = new SidebarNavItem[5];
        readonly Panel[] _pages = new Panel[5];
        readonly List<Action<int>> _pageRelayout = new List<Action<int>>();
        Panel _contentHost;
        Label _lblToast;
        StatusPill _sidebarRegionPill;
        Timer _toastTimer;
        Point _dragOffset;
        bool _dragging;
        int _activeTab = -1;

        // Performance controls
        PillSwitch _swTrim, _swPrune, _swTextures, _swNoThrottle, _swHiResTimer, _swPowerPlan, _swNoFso;
        PillStepper _stThresh, _stTick;
        PillSegment _segPrio, _segAffinity;

        // Engine Settings controls
        PillSegment _segRenderer, _segMsaa;
        PillSwitch _swTexQ, _swFrmQ, _swVoxel, _swGraySky, _swAltEnter, _swDpi, _swUnlock240;
        PillStepper _stTexQ, _stFrmQ, _stGrass, _stCsg, _stTargetFps;

        // Server Region controls
        PillSwitch _swRegionLock, _swRegionOverlay, _swAutoWebProtocol;
        RoundedComboBox _cmbRegion;
        PillStepper _stMaxScan;
        RoundedTextBox _txtCookie, _txtPlaceId;
        StatusPill _cookieStatusPill, _webProtocolPill;

        // Fast Flags controls
        RoundedTextBox _txtCustomFlags, _txtPreview;

        // Installation controls
        Label _lblClientPath, _lblClientStatus;

        const int SidebarWidth = 218;
        const int ResizeGrip = 6;

        public MainForm(OptiStrapConfig cfg, int initialTab = 0) {
            _cfg = cfg;
            Text = "OptiStrap";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(880, 590);
            MinimumSize = new Size(780, 510);
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.5f);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { }

            _toastTimer = new Timer { Interval = 2600 };
            _toastTimer.Tick += (s, e) => {
                _toastTimer.Stop();
                if (_lblToast != null) _lblToast.Text = "";
            };

            BuildShell();
            BuildPerformancePage();
            BuildEnginePage();
            BuildServerRegionPage();
            BuildFastFlagsPage();
            BuildInstallationPage();
            LoadValues();
            SelectTab(Math.Max(0, Math.Min(4, initialTab)));

            Opacity = 0.0;
            Shown += (s, e) => {
                var fade = new Timer { Interval = 15 };
                fade.Tick += (fs, fe) => {
                    if (Opacity >= 0.98) {
                        Opacity = 1.0;
                        fade.Stop();
                        fade.Dispose();
                    } else {
                        Opacity += 0.14;
                    }
                };
                fade.Start();
            };
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Theme.TryApplyRoundedWindow(Handle);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14f))
            using (var pen = new Pen(Theme.Border, 1f)) {
                e.Graphics.DrawPath(pen, path);
            }
        }

        protected override void WndProc(ref Message m) {
            const int WM_NCHITTEST = 0x84;
            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal) {
                Point pt = PointToClient(new Point(m.LParam.ToInt32() & 0xFFFF, m.LParam.ToInt32() >> 16));
                bool left = pt.X <= ResizeGrip;
                bool right = pt.X >= Width - ResizeGrip;
                bool top = pt.Y <= ResizeGrip;
                bool bottom = pt.Y >= Height - ResizeGrip;
                if (top && left) { m.Result = (IntPtr)13; return; }
                if (top && right) { m.Result = (IntPtr)14; return; }
                if (bottom && left) { m.Result = (IntPtr)16; return; }
                if (bottom && right) { m.Result = (IntPtr)17; return; }
                if (left) { m.Result = (IntPtr)10; return; }
                if (right) { m.Result = (IntPtr)11; return; }
                if (top) { m.Result = (IntPtr)12; return; }
                if (bottom) { m.Result = (IntPtr)15; return; }
            }
            base.WndProc(ref m);
        }

        void AttachDrag(Control c) {
            c.MouseDown += (s, e) => {
                if (e.Button == MouseButtons.Left) {
                    _dragging = true;
                    _dragOffset = PointToClient(Cursor.Position);
                }
            };
            c.MouseMove += (s, e) => {
                if (_dragging && e.Button == MouseButtons.Left) {
                    Point cur = Cursor.Position;
                    Location = new Point(cur.X - _dragOffset.X, cur.Y - _dragOffset.Y);
                }
            };
            c.MouseUp += (s, e) => { _dragging = false; };
        }

        void BuildShell() {
            // Left Sidebar (flush obsidian surface — no harsh vertical border)
            var sidebar = new Panel {
                Dock = DockStyle.Left,
                Width = SidebarWidth,
                BackColor = Theme.BgSidebar,
                Padding = new Padding(16, 18, 12, 16)
            };
            AttachDrag(sidebar);

            // Brand header with embedded monochrome logo mark
            var brandPanel = new Panel { Location = new Point(16, 18), Size = new Size(176, 46), BackColor = Color.Transparent };
            brandPanel.Paint += (s, e) => {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (var path = Theme.RoundedRect(new RectangleF(0.5f, 4.5f, 34f, 34f), 11f))
                using (var br = new SolidBrush(Theme.BgCard))
                using (var pen = new Pen(Theme.Border, 1f)) {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }
                Image logo = Theme.LoadEmbeddedLogo();
                if (logo != null) {
                    g.DrawImage(logo, 5.5f, 9.5f, 24f, 24f);
                }
                using (var fTitle = new Font("Segoe UI", 11.5f, FontStyle.Bold))
                using (var fSub = new Font("Segoe UI", 8f))
                using (var bMain = new SolidBrush(Theme.TextMain))
                using (var bSub = new SolidBrush(Theme.TextMuted)) {
                    g.DrawString("OptiStrap", fTitle, bMain, 44, 4);
                    g.DrawString("Optimization Suite", fSub, bSub, 45, 24);
                }
            };
            AttachDrag(brandPanel);
            sidebar.Controls.Add(brandPanel);

            string[] navLabels = { "Performance", "Engine Settings", "Server Region", "Fast Flags", "Installation" };
            for (int i = 0; i < 5; i++) {
                int idx = i;
                var item = new SidebarNavItem {
                    Text = navLabels[i],
                    IconKind = i,
                    Location = new Point(14, 84 + i * 44),
                    Size = new Size(SidebarWidth - 26, 38)
                };
                item.Click += (s, e) => SelectTab(idx);
                _navItems[i] = item;
                sidebar.Controls.Add(item);
            }

            _sidebarRegionPill = new StatusPill {
                Text = "Region: Auto",
                DotColor = Theme.StatusBlue,
                Size = new Size(SidebarWidth - 26, 28),
                Location = new Point(14, sidebar.Height - 92),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            sidebar.Controls.Add(_sidebarRegionPill);

            // Primary Launch action anchored cleanly at bottom of sidebar
            var btnLaunch = new PillButton {
                Text = "Save & Launch",
                Style = PillButtonStyle.Primary,
                CornerRadius = 19,
                Size = new Size(SidebarWidth - 26, 38),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            btnLaunch.Location = new Point(14, sidebar.Height - 54);
            btnLaunch.Click += (s, e) => {
                SaveValues();
                Hide();
                Optimizer.LaunchAndManage(_cfg, "");
                Close();
            };
            sidebar.Controls.Add(btnLaunch);

            // Right main area (flush obsidian)
            var rightShell = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow };

            // Compact top bar for dragging + window buttons
            var topBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Theme.BgWindow };
            AttachDrag(topBar);

            var btnClose = new PillButton {
                Text = "×",
                Style = PillButtonStyle.DangerGhost,
                CornerRadius = 13,
                Size = new Size(28, 26),
                Font = new Font("Segoe UI", 12f, FontStyle.Regular),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClose.Location = new Point(topBar.Width - 40, 8);
            btnClose.Click += (s, e) => Close();

            var btnMin = new PillButton {
                Text = "−",
                Style = PillButtonStyle.Ghost,
                CornerRadius = 13,
                Size = new Size(28, 26),
                Font = new Font("Segoe UI", 11f, FontStyle.Regular),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnMin.Location = new Point(topBar.Width - 72, 8);
            btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;

            topBar.Controls.Add(btnClose);
            topBar.Controls.Add(btnMin);

            // Flush bottom utility bar
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Theme.BgWindow };

            _lblToast = new Label {
                Text = "",
                UseMnemonic = false,
                Location = new Point(24, 17),
                Size = new Size(340, 20),
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.8f)
            };
            var btnSave = new PillButton {
                Text = "Save Changes",
                Style = PillButtonStyle.Secondary,
                CornerRadius = 16,
                Size = new Size(124, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnSave.Location = new Point(footer.Width - 148, 10);
            btnSave.Click += (s, e) => {
                SaveValues();
                if (_txtPreview != null) _txtPreview.Inner.Text = _cfg.BuildFFlagsJsonPretty();
                ShowToast("Configuration saved.");
            };
            footer.Controls.Add(_lblToast);
            footer.Controls.Add(btnSave);

            _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWindow };

            rightShell.Controls.Add(_contentHost);
            rightShell.Controls.Add(topBar);
            rightShell.Controls.Add(footer);

            Controls.Add(rightShell);
            Controls.Add(sidebar);
        }

        void ShowToast(string msg) {
            _lblToast.Text = msg;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        Panel CreateScrollPage(int index, string heading, string subtitle, out List<Control> cardList) {
            var page = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgWindow,
                AutoScroll = true,
                Visible = false
            };
            page.HandleCreated += (s, e) => Theme.ApplyDarkScrollbars(page.Handle);

            var hdr = new Label {
                Text = heading,
                UseMnemonic = false,
                Location = new Point(24, 0),
                AutoSize = true,
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 15.5f, FontStyle.Bold)
            };
            var sub = new Label {
                Text = subtitle,
                UseMnemonic = false,
                Location = new Point(25, 31),
                AutoSize = true,
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9f)
            };
            page.Controls.Add(hdr);
            page.Controls.Add(sub);

            var cards = new List<Control>();
            cardList = cards;

            Action<int> relayout = (availW) => {
                int w = Math.Max(360, availW - 48);
                int y = 60;
                foreach (var c in cards) {
                    if (c is Label) {
                        c.Location = new Point(26, y);
                        y += c.Height + 5;
                    } else {
                        c.Location = new Point(24, y);
                        c.Width = w;
                        LayoutCardRows(c);
                        y += c.Height + 12;
                    }
                }
                page.AutoScrollMinSize = new Size(0, y + 6);
            };

            _pageRelayout.Add(relayout);
            page.Resize += (s, e) => {
                int sb = page.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
                relayout(page.ClientSize.Width - sb);
            };

            _pages[index] = page;
            _contentHost.Controls.Add(page);
            return page;
        }

        Label AddSectionLabel(Panel page, List<Control> cards, string text) {
            var lbl = new Label {
                Text = text.ToUpperInvariant(),
                UseMnemonic = false,
                AutoSize = true,
                Height = 16,
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            page.Controls.Add(lbl);
            cards.Add(lbl);
            return lbl;
        }

        RoundedCard AddCard(Panel page, List<Control> cards) {
            var card = new RoundedCard { CornerRadius = 18, Height = 20 };
            page.Controls.Add(card);
            cards.Add(card);
            return card;
        }

        Panel AddSettingRow(RoundedCard card, string title, string desc, Control rightCtrl, bool showDivider) {
            var row = new Panel {
                Height = string.IsNullOrEmpty(desc) ? 46 : 54,
                BackColor = Color.Transparent,
                Tag = rightCtrl
            };
            if (showDivider) {
                row.Paint += (s, e) => {
                    using (var pen = new Pen(Theme.Divider, 1f))
                        e.Graphics.DrawLine(pen, 16, row.Height - 1, row.Width - 16, row.Height - 1);
                };
            }

            var lblTitle = new Label {
                Text = title,
                UseMnemonic = false,
                Location = new Point(16, string.IsNullOrEmpty(desc) ? 13 : 9),
                AutoSize = true,
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold)
            };
            row.Controls.Add(lblTitle);

            if (!string.IsNullOrEmpty(desc)) {
                var lblDesc = new Label {
                    Text = desc,
                    UseMnemonic = false,
                    Location = new Point(16, 28),
                    AutoSize = true,
                    ForeColor = Theme.TextSub,
                    BackColor = Color.Transparent,
                    Font = new Font("Segoe UI", 8.4f)
                };
                row.Controls.Add(lblDesc);
            }

            if (rightCtrl != null) {
                row.Controls.Add(rightCtrl);
            }

            card.Controls.Add(row);
            return row;
        }

        static void LayoutCardRows(Control card) {
            if (card.Tag as string == "custom") {
                int cw = card.Width;
                foreach (Control child in card.Controls) {
                    if (child is RoundedTextBox || child is Label) {
                        child.Width = cw - 32;
                    }
                }
                return;
            }

            int y = 4;
            foreach (Control c in card.Controls) {
                var row = c as Panel;
                if (row == null) continue;
                row.Location = new Point(0, y);
                row.Width = card.Width;

                var rightCtrl = row.Tag as Control;
                if (rightCtrl != null) {
                    rightCtrl.Location = new Point(row.Width - rightCtrl.Width - 16, (row.Height - rightCtrl.Height) / 2);
                    int maxTextW = Math.Max(120, rightCtrl.Left - 28);
                    foreach (Control child in row.Controls) {
                        var lbl = child as Label;
                        if (lbl != null) {
                            lbl.AutoSize = false;
                            lbl.Width = maxTextW;
                            lbl.Height = 20;
                            lbl.AutoEllipsis = true;
                        }
                    }
                }
                y += row.Height;
            }
            card.Height = y + 4;
        }

        void BuildPerformancePage() {
            List<Control> cards;
            var page = CreateScrollPage(0, "Performance", "CPU scheduling, timer precision, memory trimming, and cache cleanup.", out cards);

            AddSectionLabel(page, cards, "CPU & Scheduler");
            var cardCpu = AddCard(page, cards);
            _segPrio = new PillSegment { Items = new[] { "Normal", "Above Normal", "High" }, Width = 282 };
            AddSettingRow(cardCpu, "Process Priority", "CPU priority assigned to RobloxPlayerBeta.", _segPrio, true);

            _segAffinity = new PillSegment { Items = new[] { "All Cores", "Skip Core 0", "Physical" }, Width = 264 };
            AddSettingRow(cardCpu, "CPU Core Affinity", "Isolates Roblox from Core 0 interrupts or SMT threads.", _segAffinity, true);

            _swNoThrottle = new PillSwitch();
            AddSettingRow(cardCpu, "Disable Power Throttling", "Locks Roblox to P-cores and disables EcoQoS throttling.", _swNoThrottle, true);

            _swHiResTimer = new PillSwitch();
            AddSettingRow(cardCpu, "0.5ms System Timer", "Raises Windows timer resolution while playing (restored on exit).", _swHiResTimer, true);

            _swPowerPlan = new PillSwitch();
            AddSettingRow(cardCpu, "Auto High-Performance Plan", "Activates High Performance power plan during sessions.", _swPowerPlan, true);

            _swNoFso = new PillSwitch();
            AddSettingRow(cardCpu, "Disable Fullscreen Optimizations", "Cuts DWM composition latency on RobloxPlayerBeta.exe.", _swNoFso, false);

            AddSectionLabel(page, cards, "Memory Trimmer");
            var cardMem = AddCard(page, cards);
            _swTrim = new PillSwitch();
            _swTrim.CheckedChanged += (s, e) => UpdateDependentStates();
            AddSettingRow(cardMem, "Working-Set Trimmer", "Trims idle Roblox memory pages while a session is active.", _swTrim, true);

            _stThresh = new PillStepper { Minimum = 200, Maximum = 1024, Step = 25, Suffix = " MB", Width = 128 };
            AddSettingRow(cardMem, "Trim Threshold", "Trigger trimming whenever working set rises above this cap.", _stThresh, true);

            _stTick = new PillStepper { Minimum = 1000, Maximum = 30000, Step = 500, Suffix = " ms", Width = 128 };
            AddSettingRow(cardMem, "Poll Interval", "How frequently OptiStrap checks Roblox memory usage.", _stTick, false);

            AddSectionLabel(page, cards, "Assets & Cache");
            var cardSys = AddCard(page, cards);
            _swPrune = new PillSwitch();
            AddSettingRow(cardSys, "Prune Cache on Launch", "Clears Downloads, logs, and temporary Roblox files before start.", _swPrune, true);

            _swTextures = new PillSwitch();
            AddSettingRow(cardSys, "1x1 Terrain & Sky Stubs", "Replaces heavy terrain and sky textures with minimal stubs.", _swTextures, false);
        }

        void BuildEnginePage() {
            List<Control> cards;
            var page = CreateScrollPage(1, "Engine Settings", "Frame rate cap, rendering backend, quality overrides, and display.", out cards);

            AddSectionLabel(page, cards, "Frame Rate");
            var cardFps = AddCard(page, cards);
            _stTargetFps = new PillStepper { Minimum = 60, Maximum = 999, Step = 30, Suffix = " FPS", Width = 136 };
            AddSettingRow(cardFps, "Target Frame Rate", "Writes FramerateCap in GlobalBasicSettings_13.xml.", _stTargetFps, true);

            _swUnlock240 = new PillSwitch();
            AddSettingRow(cardFps, "Attempt Unlock Past 240 FPS", "Writes >240 cap + DFIntTaskSchedulerTargetFps (may clamp on live builds).", _swUnlock240, false);

            AddSectionLabel(page, cards, "Rendering Pipeline");
            var cardRender = AddCard(page, cards);
            _segRenderer = new PillSegment { Items = new[] { "D3D11", "Vulkan", "OpenGL" }, Width = 222 };
            AddSettingRow(cardRender, "Graphics Backend", "Preferred graphics API passed via allowlisted flags.", _segRenderer, true);

            _segMsaa = new PillSegment { Items = new[] { "1x", "2x", "4x" }, Width = 148 };
            AddSettingRow(cardRender, "MSAA Samples", "Anti-aliasing sample count (1x disables MSAA overhead).", _segMsaa, true);

            _swVoxel = new PillSwitch();
            AddSettingRow(cardRender, "Pause Voxelizer", "Reduces voxel lighting recalculation churn during play.", _swVoxel, true);

            _swGraySky = new PillSwitch();
            AddSettingRow(cardRender, "Gray Sky (No Skybox)", "Replaces skybox rendering with flat gray via allowlisted flag.", _swGraySky, false);

            AddSectionLabel(page, cards, "Quality & Geometry");
            var cardQual = AddCard(page, cards);

            var texRight = new Panel { Size = new Size(182, 30), BackColor = Color.Transparent };
            _swTexQ = new PillSwitch { Location = new Point(0, 3) };
            _swTexQ.CheckedChanged += (s, e) => UpdateDependentStates();
            _stTexQ = new PillStepper { Minimum = 0, Maximum = 3, Step = 1, Location = new Point(54, 0), Width = 128 };
            texRight.Controls.Add(_swTexQ);
            texRight.Controls.Add(_stTexQ);
            AddSettingRow(cardQual, "Texture Quality Override", "Force texture mip level from 0 (lowest) to 3 (highest).", texRight, true);

            var frmRight = new Panel { Size = new Size(182, 30), BackColor = Color.Transparent };
            _swFrmQ = new PillSwitch { Location = new Point(0, 3) };
            _swFrmQ.CheckedChanged += (s, e) => UpdateDependentStates();
            _stFrmQ = new PillStepper { Minimum = 1, Maximum = 21, Step = 1, Location = new Point(54, 0), Width = 128 };
            frmRight.Controls.Add(_swFrmQ);
            frmRight.Controls.Add(_stFrmQ);
            AddSettingRow(cardQual, "FRM Quality Override", "Locks frame rate manager quality level (1 to 21).", frmRight, true);

            _stGrass = new PillStepper { Minimum = 0, Maximum = 100, Step = 10, Width = 128 };
            AddSettingRow(cardQual, "Grass Distance", "Maximum terrain grass render distance (0 disables grass).", _stGrass, true);

            _stCsg = new PillStepper { Minimum = 0, Maximum = 1000, Step = 50, Width = 128 };
            AddSettingRow(cardQual, "CSG LOD Distance", "Switching distance for union mesh level of detail.", _stCsg, false);

            AddSectionLabel(page, cards, "Display");
            var cardDisp = AddCard(page, cards);
            _swAltEnter = new PillSwitch();
            AddSettingRow(cardDisp, "Alt+Enter Fullscreen", "Enables manual exclusive fullscreen switching.", _swAltEnter, true);

            _swDpi = new PillSwitch();
            AddSettingRow(cardDisp, "Disable DPI Scaling", "Renders at native resolution without Windows DPI stretch.", _swDpi, false);
        }

        void BuildServerRegionPage() {
            List<Control> cards;
            var page = CreateScrollPage(2, "Server Region", "Lock joins to Los Angeles or any preferred Roblox datacenter region.", out cards);

            AddSectionLabel(page, cards, "Region Targeting");
            var cardReg = AddCard(page, cards);

            _swRegionLock = new PillSwitch();
            _swRegionLock.CheckedChanged += (s, e) => { UpdateDependentStates(); RefreshRegionPills(); };
            AddSettingRow(cardReg, "Lock Server Region on Join", "Automatically find and join a server in your selected region.", _swRegionLock, true);

            _cmbRegion = new RoundedComboBox {
                Items = RegionManager.GetRegionNames(),
                Width = 196
            };
            _cmbRegion.SelectedIndexChanged += (s, e) => RefreshRegionPills();
            AddSettingRow(cardReg, "Preferred Region", "Target datacenter city for Play clicks and Quick Join.", _cmbRegion, true);

            _stMaxScan = new PillStepper { Minimum = 3, Maximum = 40, Step = 2, Suffix = " srvs", Width = 132 };
            AddSettingRow(cardReg, "Max Servers to Scan", "How many public servers to inspect before falling back.", _stMaxScan, true);

            _swRegionOverlay = new PillSwitch();
            AddSettingRow(cardReg, "Live Server Region Overlay", "Show a brief rounded badge with your connected server city.", _swRegionOverlay, true);

            _swAutoWebProtocol = new PillSwitch();
            AddSettingRow(cardReg, "Web Browser Integration (roblox.com)", "Keep roblox-player:// routed through OptiStrap for browser Play clicks.", _swAutoWebProtocol, false);

            AddSectionLabel(page, cards, "Roblox Session Cookie (For Pre-Join Region Lock)");
            var cardAuth = AddCard(page, cards);
            cardAuth.Tag = "custom";
            cardAuth.Height = 148;

            _cookieStatusPill = new StatusPill {
                Location = new Point(16, 14),
                Size = new Size(210, 26),
                Text = "Not Set • Monitor-Only Mode",
                DotColor = Theme.StatusAmber
            };
            _webProtocolPill = new StatusPill {
                Location = new Point(234, 14),
                Size = new Size(190, 26),
                Text = "Web: Checking...",
                DotColor = Theme.StatusBlue
            };
            var lblAuthHint = new Label {
                Text = "Encrypted locally via Windows DPAPI. Required for pre-join region locking via gamejoin.roblox.com.",
                UseMnemonic = false,
                Location = new Point(16, 48),
                Height = 18,
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.3f)
            };
            _txtCookie = new RoundedTextBox(false, true, true, true) {
                Location = new Point(16, 74),
                Height = 32
            };
            var btnSaveCookie = new PillButton {
                Text = "Save Cookie",
                Style = PillButtonStyle.Primary,
                CornerRadius = 15,
                Size = new Size(106, 30),
                Location = new Point(16, 112)
            };
            btnSaveCookie.Click += (s, e) => {
                string val = _txtCookie.Inner.Text.Trim();
                if (string.IsNullOrEmpty(val)) {
                    ShowToast("Paste your .ROBLOSECURITY cookie first.");
                    return;
                }
                _cfg.SetCookie(val);
                _cfg.Save();
                _txtCookie.Inner.Text = "";
                RefreshRegionPills();
                ShowToast("Cookie encrypted & saved with Windows DPAPI.");
            };
            var btnClearCookie = new PillButton {
                Text = "Clear",
                Style = PillButtonStyle.Secondary,
                CornerRadius = 15,
                Size = new Size(76, 30),
                Location = new Point(130, 112)
            };
            btnClearCookie.Click += (s, e) => {
                _cfg.SetCookie("");
                _cfg.Save();
                _txtCookie.Inner.Text = "";
                RefreshRegionPills();
                ShowToast("Saved cookie cleared.");
            };

            cardAuth.Controls.Add(_cookieStatusPill);
            cardAuth.Controls.Add(_webProtocolPill);
            cardAuth.Controls.Add(lblAuthHint);
            cardAuth.Controls.Add(_txtCookie);
            cardAuth.Controls.Add(btnSaveCookie);
            cardAuth.Controls.Add(btnClearCookie);

            AddSectionLabel(page, cards, "Quick Join by Place ID");
            var cardQuick = AddCard(page, cards);
            cardQuick.Tag = "custom";
            cardQuick.Height = 82;

            var lblQuick = new Label {
                Text = "Launch directly into your selected region by Place ID (requires saved cookie).",
                UseMnemonic = false,
                Location = new Point(16, 12),
                Height = 18,
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.4f)
            };
            _txtPlaceId = new RoundedTextBox(false, true, true, false) {
                Location = new Point(16, 36),
                Size = new Size(240, 32)
            };
            var btnQuickJoin = new PillButton {
                Text = "Join Region",
                Style = PillButtonStyle.Primary,
                CornerRadius = 16,
                Size = new Size(118, 32),
                Location = new Point(266, 36)
            };
            btnQuickJoin.Click += (s, e) => {
                SaveValues();
                string pid = _txtPlaceId.Inner.Text.Trim();
                if (string.IsNullOrEmpty(pid)) {
                    ShowToast("Enter a Roblox Place ID first.");
                    return;
                }
                string cookie = _cfg.GetCookie();
                if (string.IsNullOrEmpty(cookie)) {
                    ShowToast("Save your .ROBLOSECURITY cookie above to Quick Join.");
                    return;
                }
                ShowToast("Requesting auth ticket...");
                Application.DoEvents();
                string uri = RegionManager.BuildPlayUriFromPlaceId(pid, cookie);
                if (string.IsNullOrEmpty(uri)) {
                    ShowToast("Failed to get auth ticket — check your cookie.");
                    return;
                }
                Hide();
                Optimizer.LaunchAndManage(_cfg, uri);
                Close();
            };

            var btnExportWeb = new PillButton {
                Text = "Export Web Script",
                Style = PillButtonStyle.Secondary,
                CornerRadius = 16,
                Size = new Size(138, 32),
                Location = new Point(392, 36)
            };
            btnExportWeb.Click += (s, e) => {
                string region = _cmbRegion != null ? _cmbRegion.SelectedItem : _cfg.TargetRegion;
                string scriptPath = RegionManager.ExportWebUserscript(region);
                ShowToast("Exported " + System.IO.Path.GetFileName(scriptPath));
                try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + scriptPath + "\""); } catch { }
            };

            cardQuick.Controls.Add(lblQuick);
            cardQuick.Controls.Add(_txtPlaceId);
            cardQuick.Controls.Add(btnQuickJoin);
            cardQuick.Controls.Add(btnExportWeb);
        }

        void BuildFastFlagsPage() {
            List<Control> cards;
            var page = CreateScrollPage(3, "Fast Flags", "Custom allowlisted overrides and live ClientAppSettings.json output.", out cards);

            AddSectionLabel(page, cards, "Custom Overrides");
            var cardCustom = AddCard(page, cards);
            cardCustom.Tag = "custom";
            cardCustom.Height = 114;

            var lblC = new Label {
                Text = "Merged into ClientAppSettings.json on save or launch (valid JSON object).",
                UseMnemonic = false,
                Location = new Point(16, 12),
                Height = 18,
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5f)
            };
            _txtCustomFlags = new RoundedTextBox(false, true) {
                Location = new Point(16, 36),
                Height = 64
            };
            cardCustom.Controls.Add(lblC);
            cardCustom.Controls.Add(_txtCustomFlags);

            AddSectionLabel(page, cards, "Generated Preview");
            var cardPrev = AddCard(page, cards);
            cardPrev.Tag = "custom";
            cardPrev.Height = 204;

            var lblP = new Label {
                Text = "Effective ClientAppSettings.json written to the active Roblox version.",
                UseMnemonic = false,
                Location = new Point(16, 12),
                Height = 18,
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5f)
            };
            _txtPreview = new RoundedTextBox(true, true) {
                Location = new Point(16, 36),
                Height = 152
            };
            cardPrev.Controls.Add(lblP);
            cardPrev.Controls.Add(_txtPreview);
        }

        void BuildInstallationPage() {
            List<Control> cards;
            var page = CreateScrollPage(4, "Installation", "Client status, protocol integration, and on-disk actions.", out cards);

            AddSectionLabel(page, cards, "Client Status");
            var cardInfo = AddCard(page, cards);
            cardInfo.Tag = "custom";
            cardInfo.Height = 84;

            string ver = Optimizer.FindAnyVersionDir();
            _lblClientStatus = new Label {
                Text = string.IsNullOrEmpty(ver) ? "No local client detected — will auto-deploy on launch" : "Managed Roblox client ready",
                Location = new Point(16, 16),
                Height = 22,
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold)
            };
            _lblClientPath = new Label {
                Text = string.IsNullOrEmpty(ver) ? Deployer.VersionsRoot : ver,
                Location = new Point(16, 42),
                Height = 24,
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Consolas", 8.5f),
                AutoEllipsis = true
            };
            cardInfo.Controls.Add(_lblClientStatus);
            cardInfo.Controls.Add(_lblClientPath);

            AddSectionLabel(page, cards, "Protocol & Maintenance");
            var cardAct = AddCard(page, cards);

            var btnReg = new PillButton { Text = "Register", Style = PillButtonStyle.Secondary, Size = new Size(110, 30) };
            btnReg.Click += (s, e) => {
                Optimizer.RegisterProtocol(Assembly.GetExecutingAssembly().Location);
                ShowToast("Registered OptiStrap for roblox-player:// links.");
            };
            AddSettingRow(cardAct, "Register Protocol Handler", "Route website Play clicks (roblox-player://) through OptiStrap.", btnReg, true);

            var btnUnreg = new PillButton { Text = "Restore", Style = PillButtonStyle.Secondary, Size = new Size(110, 30) };
            btnUnreg.Click += (s, e) => {
                Optimizer.RestoreStockProtocol();
                ShowToast("Restored stock RobloxPlayerBeta.exe protocol.");
            };
            AddSettingRow(cardAct, "Restore Stock Protocol", "Revert roblox-player:// links back to RobloxPlayerBeta.exe.", btnUnreg, true);

            var btnApply = new PillButton { Text = "Apply Now", Style = PillButtonStyle.Secondary, Size = new Size(110, 30) };
            btnApply.Click += (s, e) => {
                SaveValues();
                string v = Optimizer.FindAnyVersionDir();
                if (_cfg.PruneCache) Optimizer.PruneCaches();
                Optimizer.ApplyFFlags(v, _cfg);
                Optimizer.ApplyBasicSettings(_cfg);
                Optimizer.ApplyFullscreenOptimizationsFlag(v, _cfg.DisableFullscreenOpt);
                Optimizer.ApplyTextureStubs(v, _cfg.StripTextures);
                ShowToast("Applied FFlags, cache prune, and texture settings.");
            };
            AddSettingRow(cardAct, "Apply Disk Cuts Now", "Write FFlags, prune caches, and apply texture stubs without launching.", btnApply, false);
        }

        void SelectTab(int idx) {
            if (_activeTab == idx) return;
            if (idx == 3 && _activeTab >= 0) {
                SaveValues();
                _txtPreview.Inner.Text = _cfg.BuildFFlagsJsonPretty();
            }
            _activeTab = idx;
            for (int i = 0; i < 5; i++) {
                _pages[i].Visible = (i == idx);
                _navItems[i].Active = (i == idx);
            }
            int sb = _pages[idx].VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
            _pageRelayout[idx](_pages[idx].ClientSize.Width - sb);
        }

        void RefreshRegionPills() {
            bool hasCookie = _cfg.HasCookie();
            if (_cookieStatusPill != null) {
                _cookieStatusPill.Text = hasCookie ? "DPAPI Encrypted • Ready" : "Not Set • Monitor-Only Mode";
                _cookieStatusPill.DotColor = hasCookie ? Theme.StatusGreen : Theme.StatusAmber;
            }
            if (_webProtocolPill != null) {
                bool webActive = Optimizer.IsProtocolRegisteredToSelf(Assembly.GetExecutingAssembly().Location);
                _webProtocolPill.Text = webActive ? "Web: OptiStrap Active" : "Web: Stock Roblox";
                _webProtocolPill.DotColor = webActive ? Theme.StatusGreen : Theme.StatusAmber;
            }
            if (_sidebarRegionPill != null && _cmbRegion != null && _swRegionLock != null) {
                var def = RegionManager.FindRegion(_cmbRegion.SelectedItem);
                if (!_swRegionLock.Checked || def.ShortCode == "AUTO") {
                    _sidebarRegionPill.Text = "Region: Auto";
                    _sidebarRegionPill.DotColor = Theme.TextMuted;
                } else if (hasCookie) {
                    _sidebarRegionPill.Text = def.ShortCode + " • Locked";
                    _sidebarRegionPill.DotColor = Theme.StatusGreen;
                } else {
                    _sidebarRegionPill.Text = def.ShortCode + " • No Cookie";
                    _sidebarRegionPill.DotColor = Theme.StatusAmber;
                }
            }
        }

        void UpdateDependentStates() {
            if (_stThresh != null) _stThresh.Enabled = _swTrim.Checked;
            if (_stTick != null) _stTick.Enabled = _swTrim.Checked;
            if (_stTexQ != null) _stTexQ.Enabled = _swTexQ.Checked;
            if (_stFrmQ != null) _stFrmQ.Enabled = _swFrmQ.Checked;
            if (_stMaxScan != null && _swRegionLock != null) _stMaxScan.Enabled = _swRegionLock.Checked;
        }

        void LoadValues() {
            _swTrim.SetCheckedImmediate(_cfg.EnableWsTrim);
            _stThresh.Value = _cfg.WsThresholdMb;
            _stTick.Value = _cfg.WsTickMs;
            _swPrune.SetCheckedImmediate(_cfg.PruneCache);
            _swTextures.SetCheckedImmediate(_cfg.StripTextures);
            _segPrio.SelectedIndex = Math.Max(0, Math.Min(2, _cfg.ProcessPriorityIndex));
            _segAffinity.SelectedIndex = Math.Max(0, Math.Min(2, _cfg.CpuAffinityMode));
            _swNoThrottle.SetCheckedImmediate(_cfg.DisablePowerThrottling);
            _swHiResTimer.SetCheckedImmediate(_cfg.HighResTimer);
            _swPowerPlan.SetCheckedImmediate(_cfg.AutoHighPerfPowerPlan);
            _swNoFso.SetCheckedImmediate(_cfg.DisableFullscreenOpt);

            _stTargetFps.Value = _cfg.TargetFps;
            _swUnlock240.SetCheckedImmediate(_cfg.UnlockPast240);
            _segRenderer.SelectedIndex = (int)_cfg.Renderer;
            _swTexQ.SetCheckedImmediate(_cfg.TextureQualityOverride);
            _stTexQ.Value = _cfg.TextureQualityLevel;
            _swFrmQ.SetCheckedImmediate(_cfg.FrmQualityOverride);
            _stFrmQ.Value = _cfg.FrmQualityLevel;
            _segMsaa.SelectedIndex = _cfg.MsaaSamples == 4 ? 2 : (_cfg.MsaaSamples == 2 ? 1 : 0);
            _stGrass.Value = _cfg.GrassDistance;
            _stCsg.Value = _cfg.CsgLodDistance;
            _swVoxel.SetCheckedImmediate(_cfg.PauseVoxelizer);
            _swGraySky.SetCheckedImmediate(_cfg.GraySky);
            _swAltEnter.SetCheckedImmediate(_cfg.AltEnterFullscreen);
            _swDpi.SetCheckedImmediate(_cfg.DisableDpiScale);

            _txtCustomFlags.Inner.Text = _cfg.CustomFFlagsJson;
            _txtPreview.Inner.Text = _cfg.BuildFFlagsJsonPretty();

            _swRegionLock.SetCheckedImmediate(_cfg.EnableRegionLock);
            _cmbRegion.SelectedItem = _cfg.TargetRegion;
            _stMaxScan.Value = _cfg.MaxServerScan;
            _swRegionOverlay.SetCheckedImmediate(_cfg.ShowRegionOverlay);
            _swAutoWebProtocol.SetCheckedImmediate(_cfg.AutoRegisterWebProtocol);
            _txtPlaceId.Inner.Text = _cfg.LastPlaceId ?? "";

            RefreshRegionPills();
            UpdateDependentStates();
        }

        void SaveValues() {
            _cfg.EnableWsTrim = _swTrim.Checked;
            _cfg.WsThresholdMb = _stThresh.Value;
            _cfg.WsTickMs = _stTick.Value;
            _cfg.PruneCache = _swPrune.Checked;
            _cfg.StripTextures = _swTextures.Checked;
            _cfg.ProcessPriorityIndex = _segPrio.SelectedIndex;
            _cfg.CpuAffinityMode = _segAffinity.SelectedIndex;
            _cfg.DisablePowerThrottling = _swNoThrottle.Checked;
            _cfg.HighResTimer = _swHiResTimer.Checked;
            _cfg.AutoHighPerfPowerPlan = _swPowerPlan.Checked;
            _cfg.DisableFullscreenOpt = _swNoFso.Checked;

            _cfg.TargetFps = _stTargetFps.Value;
            _cfg.UnlockPast240 = _swUnlock240.Checked;
            _cfg.Renderer = (RendererMode)_segRenderer.SelectedIndex;
            _cfg.TextureQualityOverride = _swTexQ.Checked;
            _cfg.TextureQualityLevel = _stTexQ.Value;
            _cfg.FrmQualityOverride = _swFrmQ.Checked;
            _cfg.FrmQualityLevel = _stFrmQ.Value;
            _cfg.MsaaSamples = _segMsaa.SelectedIndex == 2 ? 4 : (_segMsaa.SelectedIndex == 1 ? 2 : 1);
            _cfg.GrassDistance = _stGrass.Value;
            _cfg.CsgLodDistance = _stCsg.Value;
            _cfg.PauseVoxelizer = _swVoxel.Checked;
            _cfg.GraySky = _swGraySky.Checked;
            _cfg.AltEnterFullscreen = _swAltEnter.Checked;
            _cfg.DisableDpiScale = _swDpi.Checked;
            _cfg.CustomFFlagsJson = _txtCustomFlags.Inner.Text;

            _cfg.EnableRegionLock = _swRegionLock.Checked;
            _cfg.TargetRegion = _cmbRegion.SelectedItem;
            _cfg.MaxServerScan = _stMaxScan.Value;
            _cfg.ShowRegionOverlay = _swRegionOverlay.Checked;
            _cfg.AutoRegisterWebProtocol = _swAutoWebProtocol.Checked;
            _cfg.LastPlaceId = _txtPlaceId.Inner.Text.Trim();

            if (_cfg.AutoRegisterWebProtocol) {
                try { Optimizer.RegisterProtocol(Assembly.GetExecutingAssembly().Location); } catch { }
            }

            _cfg.Save();
            RefreshRegionPills();
        }
    }
}
