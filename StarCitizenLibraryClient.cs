using Playnite.SDK;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace StarCitizenLibrary
{
    public class StarCitizenLibraryClient : LibraryClient
    {
        private readonly StarCitizenLibrary plugin;

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private const int SW_RESTORE = 9;

        public StarCitizenLibraryClient(StarCitizenLibrary plugin)
        {
            this.plugin = plugin;
        }

        public override string Icon => Path.Combine(plugin.GetPluginFolder(), "icon.png");

        public override bool IsInstalled
        {
            get
            {
                var launcher = StarCitizenDetector.FindRsiLauncher();
                return !string.IsNullOrEmpty(launcher) && File.Exists(launcher);
            }
        }

        public override void Open()
        {
            try
            {
                var running = Process.GetProcessesByName("RSI Launcher")
                    .FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
                if (running != null)
                {
                    ShowWindow(running.MainWindowHandle, SW_RESTORE);
                    SetForegroundWindow(running.MainWindowHandle);
                    return;
                }
            }
            catch { }

            var launcher = StarCitizenDetector.FindRsiLauncher();
            if (!string.IsNullOrEmpty(launcher) && File.Exists(launcher))
            {
                Process.Start(new ProcessStartInfo(launcher) { UseShellExecute = true });
            }
        }
    }
}
