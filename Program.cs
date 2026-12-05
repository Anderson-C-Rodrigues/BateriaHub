using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace BateriaHub
{
    internal static class Program
    {
        public const string Title = "BateriaHub";
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string className, string title);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [STAThread] static int Main(string[] args)
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            if (args.Contains("--self-test")) return Tests.Run(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-results.txt"));
            if (args.Contains("--diagnostic"))
            {
                try { CompatibilityReport.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "compatibilidade.json"), CompatibilityReport.Read()); return 0; }
                catch (Exception) { return 1; }
            }
            if (args.Contains("--probe"))
            {
                string output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "diagnostico.json");
                using (BatteryMonitor monitor = new BatteryMonitor(folder, false))
                {
                    Thread.Sleep(12000);
                    string json = new JavaScriptSerializer().Serialize(new { checkedAt = DateTime.UtcNow.ToString("o"), devices = monitor.Snapshot(), interfaces = monitor.Interfaces.ToArray(), error = monitor.ScanError, discoveryError = monitor.DiscoveryError });
                    File.WriteAllText(output, json);
                }
                return 0;
            }
            bool first;
            using (Mutex single = new Mutex(true, "Local\\BateriaHub.Desktop", out first))
            using (EventWaitHandle open = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\BateriaHub.Open"))
            using (EventWaitHandle panel = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\BateriaHub.Panel"))
            using (EventWaitHandle exit = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\BateriaHub.Exit"))
            using (EventWaitHandle test = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\BateriaHub.Test"))
            using (EventWaitHandle settings = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\BateriaHub.Settings"))
            using (EventWaitHandle compatibility = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\BateriaHub.Compatibility"))
            {
                if (!first)
                {
                    if (args.Contains("--exit")) exit.Set();
                    else if (args.Contains("--panel")) panel.Set();
                    else if (args.Contains("--notification-test")) test.Set();
                    else if (args.Contains("--settings")) settings.Set();
                    else if (args.Contains("--compatibility")) compatibility.Set();
                    else open.Set();
                    return 0;
                }
                if (args.Contains("--exit")) return 0;
                SetProcessDPIAware();
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                using (BatteryMonitor monitor = new BatteryMonitor(folder))
                using (TrayApplication app = new TrayApplication(monitor, folder, open, panel, exit, test, settings, args.Contains("--panel"), compatibility))
                {
                    if (args.Contains("--settings")) app.OpenSettings();
                    if (args.Contains("--compatibility")) app.OpenCompatibility();
                    Application.Run(app);
                }
            }
            return 0;
        }
    }
}
