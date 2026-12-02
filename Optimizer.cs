using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OptiStrap {
    public static class Optimizer {
        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_POWER_THROTTLING_STATE {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetProcessInformation(IntPtr hProcess, int infoClass, ref PROCESS_POWER_THROTTLING_STATE info, int infoSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetProcessPriorityBoost(IntPtr hProcess, bool disablePriorityBoost);

        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr hMem);

        [DllImport("psapi.dll", SetLastError = true)]
        static extern bool EmptyWorkingSet(IntPtr h);

        [DllImport("winmm.dll")]
        static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        static extern uint timeEndPeriod(uint uPeriod);

        [DllImport("ntdll.dll")]
        static extern int NtSetTimerResolution(uint desiredResolution, bool setResolution, out uint currentResolution);

        [DllImport("powrprof.dll")]
        static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);

        [DllImport("powrprof.dll")]
        static extern uint PowerSetActiveScheme(IntPtr userRootPowerKey, ref Guid schemeGuid);

        static readonly Guid HighPerfPowerScheme = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

        static readonly byte[] Dds1x1 = new byte[] {
            0x44,0x44,0x53,0x20,0x7C,0,0,0,0x07,0x10,0x08,0,1,0,0,0,1,0,0,0,8,0,0,0,
            0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,
            0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,32,0,0,0,4,0,0,0,0x44,0x58,0x54,0x31,0,0,
            0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0x10,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,
            0,0,0,0,0,0,0,0,0,0,0
        };

        static readonly byte[] Png1x1 = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

        public static string RobloxDir {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox"); }
        }

        public static string FindAnyVersionDir() {
            string own = Deployer.GetInstalledVersionDir();
            if (!string.IsNullOrEmpty(own)) return own;

            string versions = Path.Combine(RobloxDir, "Versions");
            if (Directory.Exists(versions)) {
                foreach (string dir in Directory.GetDirectories(versions, "version-*")) {
                    if (File.Exists(Path.Combine(dir, "RobloxPlayerBeta.exe"))) return dir;
                }
            }
            return null;
        }

        public static void PruneCaches() {
            string[] dirs = new[] {
                Path.Combine(RobloxDir, "Downloads"),
                Path.Combine(RobloxDir, "logs"),
                Path.Combine(Path.GetTempPath(), "Roblox")
            };
            foreach (string d in dirs) {
                try {
                    if (Directory.Exists(d)) Directory.Delete(d, true);
                    Directory.CreateDirectory(d);
                } catch { }
            }
        }

        public static void ApplyFFlags(string versionDir, OptiStrapConfig cfg) {
            if (string.IsNullOrEmpty(versionDir)) return;
            string csDir = Path.Combine(versionDir, "ClientSettings");
            Directory.CreateDirectory(csDir);
            File.WriteAllText(Path.Combine(csDir, "ClientAppSettings.json"), cfg.BuildFFlagsJsonPretty());
        }

        public static void ApplyBasicSettings(OptiStrapConfig cfg) {
            string xmlPath = Path.Combine(RobloxDir, "GlobalBasicSettings_13.xml");
            if (!File.Exists(xmlPath)) return;
            try {
                string xml = File.ReadAllText(xmlPath);
                if (cfg.FrmQualityOverride) {
                    int q = Math.Max(1, Math.Min(10, cfg.FrmQualityLevel));
                    xml = Regex.Replace(xml, @"<int name=""SavedQualityLevel"">\d+</int>",
                        "<int name=\"SavedQualityLevel\">" + q + "</int>");
                    xml = Regex.Replace(xml, @"<token name=""GraphicsQualityLevel"">\d+</token>",
                        "<token name=\"GraphicsQualityLevel\">" + q + "</token>");
                }

                int fps = Math.Max(60, Math.Min(999, cfg.UnlockPast240 ? cfg.TargetFps : Math.Min(240, cfg.TargetFps)));
                if (Regex.IsMatch(xml, @"<int name=""FramerateCap"">\d+</int>")) {
                    xml = Regex.Replace(xml, @"<int name=""FramerateCap"">\d+</int>",
                        "<int name=\"FramerateCap\">" + fps + "</int>");
                }
                File.WriteAllText(xmlPath, xml);
            } catch { }
        }

        public static void ApplyFullscreenOptimizationsFlag(string versionDir, bool disableFso) {
            if (string.IsNullOrEmpty(versionDir)) return;
            string exe = Path.Combine(versionDir, "RobloxPlayerBeta.exe");
            try {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers")) {
                    if (k == null) return;
                    if (disableFso) k.SetValue(exe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE");
                    else k.DeleteValue(exe, false);
                }
            } catch { }
        }

        public static void ApplyTextureStubs(string versionDir, bool enable) {
            if (string.IsNullOrEmpty(versionDir)) return;
            string texDir = Path.Combine(versionDir, @"PlatformContent\pc\textures");
            string backupDir = Path.Combine(OptiStrapConfig.AppDir, "BackupTextures");

            if (!enable) {
                if (Directory.Exists(backupDir) && Directory.Exists(texDir)) {
                    CopyTree(backupDir, texDir);
                }
                return;
            }

            foreach (string sub in new[] { "terrain", "sky" }) {
                string src = Path.Combine(texDir, sub);
                if (!Directory.Exists(src)) continue;
                string bak = Path.Combine(backupDir, sub);
                foreach (string file in Directory.GetFiles(src, "*.*", SearchOption.AllDirectories)) {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".dds" && ext != ".png") continue;
                    string rel = file.Substring(src.Length).TrimStart('\\');
                    string bakFile = Path.Combine(bak, rel);
                    if (!File.Exists(bakFile)) {
                        Directory.CreateDirectory(Path.GetDirectoryName(bakFile));
                        File.Copy(file, bakFile, false);
                    }
                    try {
                        File.WriteAllBytes(file, ext == ".dds" ? Dds1x1 : Png1x1);
                    } catch { }
                }
            }
        }

        static void CopyTree(string src, string dst) {
            foreach (string file in Directory.GetFiles(src, "*.*", SearchOption.AllDirectories)) {
                string rel = file.Substring(src.Length).TrimStart('\\');
                string outPath = Path.Combine(dst, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                try { File.Copy(file, outPath, true); } catch { }
            }
        }

        static void ApplyCpuTuning(Process proc, OptiStrapConfig cfg) {
            try {
                if (cfg.ProcessPriorityIndex == 1) proc.PriorityClass = ProcessPriorityClass.AboveNormal;
                else if (cfg.ProcessPriorityIndex == 2) proc.PriorityClass = ProcessPriorityClass.High;
            } catch { }

            try {
                int cores = Math.Min(64, Environment.ProcessorCount);
                if (cores >= 4 && cfg.CpuAffinityMode > 0) {
                    long mask = 0;
                    if (cfg.CpuAffinityMode == 1) {
                        // Skip Core 0 (OS interrupts/DPCs)
                        for (int i = 1; i < cores; i++) mask |= (1L << i);
                    } else if (cfg.CpuAffinityMode == 2) {
                        // Even logical cores (physical cores on SMT/HT)
                        for (int i = 0; i < cores; i += 2) mask |= (1L << i);
                    }
                    if (mask != 0) proc.ProcessorAffinity = new IntPtr(mask);
                }
            } catch { }

            if (cfg.DisablePowerThrottling) {
                try {
                    // PROCESS_SET_INFORMATION (0x0200)
                    IntPtr h = OpenProcess(0x0200, false, proc.Id);
                    if (h != IntPtr.Zero) {
                        var st = new PROCESS_POWER_THROTTLING_STATE {
                            Version = 1,
                            ControlMask = 0x1 | 0x4, // EXECUTION_SPEED | IGNORE_TIMER_RESOLUTION
                            StateMask = 0            // 0 = disable throttling, prefer P-cores
                        };
                        SetProcessInformation(h, 4, ref st, Marshal.SizeOf(st));
                        SetProcessPriorityBoost(h, false);
                        CloseHandle(h);
                    }
                } catch { }
            }
        }

        static Guid? SwitchToHighPerfPowerPlan() {
            try {
                IntPtr ptr;
                if (PowerGetActiveScheme(IntPtr.Zero, out ptr) == 0 && ptr != IntPtr.Zero) {
                    Guid prev = (Guid)Marshal.PtrToStructure(ptr, typeof(Guid));
                    LocalFree(ptr);
                    Guid target = HighPerfPowerScheme;
                    if (prev != target && PowerSetActiveScheme(IntPtr.Zero, ref target) == 0) {
                        return prev;
                    }
                }
            } catch { }
            return null;
        }

        public static void RegisterProtocol(string selfExe) {
            foreach (string proto in new[] { "roblox-player", "roblox" }) {
                using (var root = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + proto)) {
                    if (root != null) {
                        root.SetValue("", "URL:Roblox Protocol");
                        root.SetValue("URL Protocol", "");
                    }
                }
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + proto + @"\shell\open\command")) {
                    if (k != null) k.SetValue("", "\"" + selfExe + "\" \"%1\"");
                }
            }
        }

        public static bool IsProtocolRegisteredToSelf(string selfExe) {
            try {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-player\shell\open\command")) {
                    if (k == null) return false;
                    string val = (k.GetValue("") as string) ?? "";
                    return val.IndexOf(selfExe, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            } catch {
                return false;
            }
        }

        public static void RestoreStockProtocol() {
            string ver = FindAnyVersionDir();
            if (string.IsNullOrEmpty(ver)) return;
            string launcher = Path.Combine(ver, "RobloxPlayerBeta.exe");
            foreach (string proto in new[] { "roblox-player", "roblox" }) {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + proto + @"\shell\open\command")) {
                    if (k != null) k.SetValue("", "\"" + launcher + "\" \"%1\"");
                }
            }
        }

        public static void LaunchAndManage(OptiStrapConfig cfg, string uriArg) {
            string ver = null;
            using (var splash = new SplashForm()) {
                splash.Show();
                Application.DoEvents();
                try {
                    ver = Deployer.EnsureLatestClient((msg, pct) => {
                        splash.SetStatus(msg, pct);
                        Application.DoEvents();
                    });
                    if (!string.IsNullOrEmpty(ver) && !string.IsNullOrEmpty(uriArg) && cfg.EnableRegionLock) {
                        uriArg = RegionManager.TryResolveRegionalUri(uriArg, cfg, (msg, pct) => {
                            splash.SetStatus(msg, pct);
                            Application.DoEvents();
                        });
                    }
                } catch (Exception ex) {
                    splash.Close();
                    MessageBox.Show("Deploy failed: " + ex.Message, "OptiStrap", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                splash.Close();
            }

            if (string.IsNullOrEmpty(ver)) return;

            if (cfg.AutoRegisterWebProtocol) {
                try { RegisterProtocol(System.Reflection.Assembly.GetExecutingAssembly().Location); } catch { }
            }

            if (cfg.PruneCache) PruneCaches();
            ApplyFFlags(ver, cfg);
            ApplyBasicSettings(cfg);
            ApplyFullscreenOptimizationsFlag(ver, cfg.DisableFullscreenOpt);
            ApplyTextureStubs(ver, cfg.StripTextures);

            bool timerRaised = false;
            Guid? prevPowerPlan = null;
            uint curRes;
            if (cfg.HighResTimer) {
                try {
                    timeBeginPeriod(1);
                    NtSetTimerResolution(5000, true, out curRes);
                    timerRaised = true;
                } catch { }
            }
            if (cfg.AutoHighPerfPowerPlan) {
                prevPowerPlan = SwitchToHighPerfPowerPlan();
            }

            try {
                var psi = new ProcessStartInfo {
                    FileName = Path.Combine(ver, "RobloxPlayerBeta.exe"),
                    Arguments = string.IsNullOrEmpty(uriArg) ? "" : ("\"" + uriArg + "\""),
                    WorkingDirectory = ver,
                    UseShellExecute = false
                };

                Process proc = Process.Start(psi);
                if (proc == null) return;

                ApplyCpuTuning(proc, cfg);

                if (cfg.ShowRegionOverlay) {
                    DateTime launchUtc = DateTime.UtcNow;
                    RegionManager.StartLogRegionMonitor(launchUtc, cfg, (geo) => {
                        bool matched = !cfg.EnableRegionLock || RegionManager.MatchesRegion(geo, cfg.TargetRegion);
                        string label = (matched ? "Server: " : "Mismatch: ") + geo.DisplayLabel;
                        Color dot = matched ? Theme.StatusGreen : Theme.StatusAmber;
                        var uiThread = new Thread(() => {
                            try {
                                using (var ov = new RegionOverlayForm(label, dot)) {
                                    Application.Run(ov);
                                }
                            } catch { }
                        });
                        uiThread.SetApartmentState(ApartmentState.STA);
                        uiThread.IsBackground = true;
                        uiThread.Start();
                    }, () => {
                        try { return proc.HasExited; } catch { return true; }
                    });
                }

                bool needLoop = cfg.EnableWsTrim || timerRaised || prevPowerPlan.HasValue || cfg.ShowRegionOverlay;
                if (!needLoop) return;

                long thresh = (long)cfg.WsThresholdMb * 1024L * 1024L;
                while (!proc.HasExited) {
                    if (cfg.EnableWsTrim) {
                        try {
                            foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta")) {
                                using (p) {
                                    if (p.WorkingSet64 > thresh) {
                                        IntPtr h = OpenProcess(0x1100, false, p.Id);
                                        if (h != IntPtr.Zero) {
                                            EmptyWorkingSet(h);
                                            CloseHandle(h);
                                        }
                                    }
                                }
                            }
                        } catch { }
                    }
                    Thread.Sleep(Math.Max(1000, cfg.WsTickMs));
                }
            } finally {
                if (timerRaised) {
                    try {
                        NtSetTimerResolution(5000, false, out curRes);
                        timeEndPeriod(1);
                    } catch { }
                }
                if (prevPowerPlan.HasValue) {
                    try {
                        Guid restore = prevPowerPlan.Value;
                        PowerSetActiveScheme(IntPtr.Zero, ref restore);
                    } catch { }
                }
            }
        }
    }

    public sealed class SplashForm : Form {
        readonly Label _lbl;
        readonly PillProgressBar _bar;

        public SplashForm() {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(420, 122);
            BackColor = Theme.BgWindow;
            TopMost = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            var title = new Label {
                Text = "OptiStrap",
                Location = new Point(54, 18),
                AutoSize = true,
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold)
            };
            _lbl = new Label {
                Text = "Preparing Roblox...",
                Location = new Point(24, 54),
                Size = new Size(372, 20),
                ForeColor = Theme.TextSub,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.8f)
            };
            _bar = new PillProgressBar {
                Location = new Point(24, 86),
                Size = new Size(372, 8)
            };

            Controls.Add(title);
            Controls.Add(_lbl);
            Controls.Add(_bar);
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Theme.TryApplyRoundedWindow(Handle);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            Image logo = Theme.LoadEmbeddedLogo();
            if (logo != null) {
                e.Graphics.DrawImage(logo, 22, 16, 24, 24);
            }
            using (var pen = new Pen(Theme.Border, 1f))
            using (var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 16f)) {
                e.Graphics.DrawPath(pen, path);
            }
        }

        public void SetStatus(string text, int pct) {
            _lbl.Text = text;
            _bar.Value = Math.Max(0, Math.Min(100, pct));
            Refresh();
        }
    }
}
