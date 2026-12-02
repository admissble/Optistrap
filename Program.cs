using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptiStrap {
    static class Program {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args) {
            try { SetProcessDPIAware(); } catch { }

            OptiStrapConfig cfg = OptiStrapConfig.Load();
            int initialTab = 0;

            if (args.Length > 0) {
                string arg = args[0];
                if (arg.Equals("-launch", StringComparison.OrdinalIgnoreCase) ||
                    arg.StartsWith("roblox-player:", StringComparison.OrdinalIgnoreCase) ||
                    arg.StartsWith("roblox:", StringComparison.OrdinalIgnoreCase)) {
                    Optimizer.LaunchAndManage(cfg, arg.Equals("-launch", StringComparison.OrdinalIgnoreCase) ? "" : arg);
                    return;
                }
                if (arg.Equals("-tab", StringComparison.OrdinalIgnoreCase) && args.Length > 1) {
                    int.TryParse(args[1], out initialTab);
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var intro = new StartupIntroForm()) {
                Application.Run(intro);
            }
            Application.Run(new MainForm(cfg, initialTab));
        }
    }
}
