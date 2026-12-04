using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BateriaHub
{
    internal sealed class TrayApplication : ApplicationContext
    {
        readonly BatteryMonitor monitor;
        readonly string settingsPath;
        readonly EventWaitHandle openEvent, panelEvent, exitEvent, testEvent, settingsEvent;
        readonly NotifyIcon tray;
        readonly NotifyIcon[] deviceTrays = new NotifyIcon[2];
        readonly string[] deviceSignatures = new string[2];
        readonly ContextMenuStrip menu;
        readonly System.Windows.Forms.Timer timer;
        readonly AlertPolicy alerts;
        readonly ToastQueue toasts = new ToastQueue();
        readonly ToolStripMenuItem headsetItem, mouseItem, snoozeItem;
        readonly TrayFlyout flyout;
        Dashboard panel;
        SettingsForm settingsForm;
        NotificationHistoryForm notificationHistory;
        string iconSignature = "";
        bool disposed;
        public Preferences Settings { get; private set; }
        public DeviceView[] Devices { get; private set; }
        public string ErrorHint = "";
        public bool Paused { get { return Settings.SnoozeUntilUtc > DateTime.UtcNow; } }
        public bool ShouldAnimate { get { return !Settings.ReduceMotion && Devices != null && Devices.Any(d => d.Online && d.Charge == ChargeState.Charging); } }
        public double Phase { get { return Settings.ReduceMotion ? -1 : (DateTime.UtcNow.TimeOfDay.TotalSeconds % 2.3) / 2.3; } }
        public string Summary { get { return Devices == null ? "Procurando dispositivos" : String.Join(" · ", Devices.Select(d => d.Name + ": " + Theme.Level(d) + ", " + Theme.Status(d))); } }
        public TrayApplication(BatteryMonitor monitor, string folder, EventWaitHandle open, EventWaitHandle showPanel, EventWaitHandle exit, EventWaitHandle test, EventWaitHandle settings, bool panelAtStart)
        {
            this.monitor = monitor; openEvent = open; panelEvent = showPanel; exitEvent = exit; testEvent = test; settingsEvent = settings;
            settingsPath = Path.Combine(folder, "settings.json"); Settings = Preferences.Load(settingsPath); alerts = new AlertPolicy(Settings.AlertHistory); Settings.AlertHistory = alerts.Memory;
            menu = new ContextMenuStrip { BackColor = Theme.Surface, ForeColor = Theme.Ink, Font = new Font("Segoe UI", 10), ShowImageMargin = false };
            headsetItem = new ToolStripMenuItem("Logitech G321") { Enabled = false }; mouseItem = new ToolStripMenuItem("DELUX M900 Pro") { Enabled = false };
            menu.Items.Add(headsetItem); menu.Items.Add(mouseItem); menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Resumo das baterias", null, (s, e) => flyout.Open());
            menu.Items.Add("Abrir painel completo", null, (s, e) => OpenPanel());
            menu.Items.Add("Personalizar e configurar…", null, (s, e) => OpenSettings());
            menu.Items.Add("Atualizar agora", null, (s, e) => Refresh());
            menu.Items.Add("Testar notificação", null, (s, e) => TestNotification());
            snoozeItem = new ToolStripMenuItem("Pausar avisos por 1 hora", null, (s, e) => ToggleSnooze()); menu.Items.Add(snoozeItem);
            menu.Items.Add("Histórico de avisos", null, (s, e) => OpenNotificationHistory());
            menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Sair do BateriaHub", null, (s, e) => ExitThread());
            tray = new NotifyIcon { Text = "BateriaHub · Iniciando", ContextMenuStrip = menu, Icon = Theme.Icon(Theme.Mint, null, false), Visible = true };
            flyout = new TrayFlyout(this);
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) { if (flyout.Visible) flyout.Hide(); else flyout.Open(); } };
            for (int i = 0; i < deviceTrays.Length; i++)
            {
                deviceTrays[i] = new NotifyIcon { ContextMenuStrip = menu, Icon = Theme.Icon(Theme.Mint, null, false), Visible = false };
                deviceTrays[i].MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) { if (flyout.Visible) flyout.Hide(); else flyout.Open(); } };
            }
            timer = new System.Windows.Forms.Timer { Interval = 1000 };
            timer.Tick += (s, e) => Tick(); Tick(); timer.Start();
            if (panelAtStart) OpenPanel();
        }
        void Tick()
        {
            if (exitEvent.WaitOne(0)) { ExitThread(); return; }
            Devices = monitor.Snapshot();
            foreach (DeviceView device in Devices) { device.ModelName = device.Name; device.Style = Settings.StyleFor(device.Id); device.Name = device.Style.Name; }
            if (openEvent.WaitOne(0)) flyout.Open();
            if (panelEvent.WaitOne(0)) OpenPanel();
            if (testEvent.WaitOne(0)) TestNotification();
            if (settingsEvent.WaitOne(0)) OpenSettings();
            if (!Paused) foreach (DeviceView d in Devices) foreach (BatteryAlert alert in alerts.Evaluate(d, Settings.Alerts && d.Style.LowAlerts, Settings.FullAlerts && d.Style.FullAlerts, d.Style.LowThreshold)) Notify(alert, Settings);
            if (alerts.Changed) { SaveSettings(); alerts.Changed = false; }
            headsetItem.Text = Devices[0].Name + " · " + Theme.Level(Devices[0]) + " · " + Theme.Status(Devices[0]);
            mouseItem.Text = Devices[1].Name + " · " + Theme.Level(Devices[1]) + " · " + Theme.Status(Devices[1]);
            string tooltip = String.Join("\n", Devices.Select(d => Short(d.Name, 12) + " " + Theme.Level(d) + (d.Charge == ChargeState.Charging ? " · carga" : !d.Online ? " · off" : ""))); tray.Text = Short(tooltip, 63);
            int[] levels = Devices.Where(d => d.Online && d.Level.HasValue).Select(d => d.Level.Value).ToArray(); int? minimum = levels.Length == 0 ? (int?)null : levels.Min();
            bool charging = Devices.Any(d => d.Online && d.Charge == ChargeState.Charging);
            DeviceView chosen = Devices.Where(d => d.Online && d.Level.HasValue).OrderBy(d => d.Level).FirstOrDefault() ?? Devices.FirstOrDefault(d => d.Online);
            Color trayColor = chosen == null ? Theme.Muted : Theme.Accent(chosen);
            string signature = minimum + ":" + charging + ":" + trayColor.ToArgb();
            if (signature != iconSignature)
            {
                Icon old = tray.Icon; tray.Icon = Theme.Icon(trayColor, minimum, charging); old.Dispose(); iconSignature = signature;
            }
            tray.Visible = !Settings.SeparateTrayIcons;
            for (int i = 0; i < deviceTrays.Length; i++)
            {
                DeviceView d = Devices[i]; deviceTrays[i].Text = Short(d.Name + " · " + Theme.Level(d) + " · " + Theme.Status(d), 63);
                string key = d.Style.ColorHex + d.Style.IconKey + d.Style.IconFile + d.Level + d.Charge + d.Online;
                if (key != deviceSignatures[i]) { Icon old = deviceTrays[i].Icon; deviceTrays[i].Icon = Theme.DeviceIcon(d); old.Dispose(); deviceSignatures[i] = key; }
                deviceTrays[i].Visible = Settings.SeparateTrayIcons;
            }
            snoozeItem.Text = Paused ? "Retomar avisos · pausados até " + Settings.SnoozeUntilUtc.ToLocalTime().ToString("HH:mm") : "Pausar avisos por 1 hora";
            snoozeItem.Checked = Paused;
            if (flyout.Visible) flyout.Invalidate();
            if (panel != null && panel.Visible) panel.RefreshState();
        }
        public void OpenPanel()
        {
            flyout.Hide(); if (panel == null || panel.IsDisposed) panel = new Dashboard(this);
            Theme.Open(panel); panel.RefreshState();
        }
        public void Refresh() { monitor.Refresh(); }
        public static string Short(string value, int maximum) { return value.Length <= maximum ? value : value.Substring(0, maximum - 1) + "…"; }
        void Notify(BatteryAlert alert, Preferences options)
        {
            alert.Seconds = options.NotificationSeconds; alert.Animate = !options.ReduceMotion;
            alert.Position = options.NotificationPosition; alert.Monitor = options.NotificationMonitor; alert.ScalePercent = options.NotificationScalePercent;
            toasts.Show(alert);
            if (options.NotificationSound) System.Media.SystemSounds.Asterisk.Play();
            Settings.RecentAlerts.Insert(0, new NotificationEntry { At = DateTime.UtcNow, Device = alert.Device ?? "Teste", Title = alert.Title, Message = alert.Message });
            if (Settings.RecentAlerts.Count > 50) Settings.RecentAlerts.RemoveRange(50, Settings.RecentAlerts.Count - 50);
        }
        public void TestNotification(Preferences options = null)
        {
            options = options ?? Settings;
            Notify(new BatteryAlert { Title = "Teste de notificação", Message = "Os avisos aparecerão aqui, mesmo com o painel fechado.", Full = true, Style = options.StyleFor("g321"), Device = "Teste" }, options); SaveSettings();
        }
        public void ToggleSnooze() { Settings.SnoozeUntilUtc = Paused ? DateTime.MinValue : DateTime.UtcNow.AddHours(1); SaveSettings(); Tick(); }
        public void OpenSettings(string deviceId = null)
        {
            flyout.Hide();
            if (settingsForm != null && !settingsForm.IsDisposed) { Theme.Open(settingsForm); return; }
            settingsForm = new SettingsForm(this, deviceId); settingsForm.FormClosed += (s, e) => settingsForm = null; Theme.Open(settingsForm);
        }
        public void OpenNotificationHistory(IWin32Window parent = null)
        {
            if (notificationHistory != null && !notificationHistory.IsDisposed) { Theme.Open(notificationHistory); return; }
            notificationHistory = new NotificationHistoryForm(this); notificationHistory.FormClosed += (s, e) => notificationHistory = null; Theme.Open(notificationHistory);
        }
        public bool ApplySettings(Preferences draft, bool startup)
        {
            bool oldStartup = IsStartupEnabled();
            draft.AlertHistory = Settings.AlertHistory; draft.RecentAlerts = Settings.RecentAlerts; draft.SnoozeUntilUtc = Settings.SnoozeUntilUtc; draft.Normalize();
            if (startup != oldStartup && !SetStartup(startup)) return false;
            try { draft.Save(settingsPath); }
            catch (Exception ex) { if (startup != oldStartup) SetStartup(oldStartup); ErrorHint = "Não foi possível salvar as escolhas: " + ex.Message; return false; }
            Settings = draft; ErrorHint = ""; iconSignature = ""; for (int i = 0; i < deviceSignatures.Length; i++) deviceSignatures[i] = ""; Tick(); return true;
        }
        public void SaveSettings()
        {
            try { Settings.Save(settingsPath); ErrorHint = ""; } catch (Exception ex) { ErrorHint = "Não foi possível salvar as preferências: " + ex.Message; }
        }
        string StartupCommand { get { return "\"" + Application.ExecutablePath + "\" --tray"; } }
        public bool IsStartupEnabled()
        {
            try { using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) return key != null && String.Equals(key.GetValue("BateriaHub") as string, StartupCommand, StringComparison.OrdinalIgnoreCase); } catch (Exception) { return false; }
        }
        public bool SetStartup(bool enabled)
        {
            try { using (RegistryKey key = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run")) { if (enabled) key.SetValue("BateriaHub", StartupCommand); else key.DeleteValue("BateriaHub", false); } return true; }
            catch (Exception ex) { ErrorHint = "Não foi possível alterar a inicialização: " + ex.Message; return false; }
        }
        protected override void ExitThreadCore() { Dispose(); base.ExitThreadCore(); }
        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true; timer.Stop(); timer.Dispose(); SaveSettings(); toasts.Dispose(); flyout.Dispose(); if (panel != null) panel.Dispose();
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Dispose();
                if (notificationHistory != null && !notificationHistory.IsDisposed) notificationHistory.Dispose();
                foreach (NotifyIcon deviceTray in deviceTrays) { deviceTray.Visible = false; Icon icon = deviceTray.Icon; deviceTray.Dispose(); icon.Dispose(); }
                tray.Visible = false; Icon old = tray.Icon; tray.Dispose(); old.Dispose(); menu.Dispose(); IconAssets.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
