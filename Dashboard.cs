using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BateriaHub
{
    internal sealed class DeviceTile : Control
    {
        readonly TrayApplication owner;
        readonly Button edit;
        readonly ToolTip tips = new ToolTip();
        public DeviceView Device;
        public bool History;
        public DeviceTile(TrayApplication owner)
        {
            this.owner = owner; DoubleBuffered = true; BackColor = Theme.Background;
            edit = Theme.Button("Editar", false, (s, e) => owner.OpenSettings(Device.Id)); edit.Size = new Size(65, 28); Controls.Add(edit);
        }
        public void Update(DeviceView device, bool history)
        {
            Device = device; History = history; AccessibleName = device.Name + ". " + Theme.Level(device) + ". " + Theme.Status(device) + ". " + device.Detail;
            tips.SetToolTip(this, device.ModelName + "\n" + device.Source + "\n" + device.Detail); Invalidate();
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (edit != null) edit.Location = new Point(Width - 83, 16); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); if (Device == null) return; Graphics g = e.Graphics; Theme.Prepare(g); DeviceView d = Device; Color accent = Theme.Accent(d);
            Theme.Box(g, new RectangleF(1, 1, Width - 3, Height - 3), Theme.Surface, Theme.Border, 14);
            Theme.Device(g, d, 19, 17, accent);
            Theme.Label(g, d.Name, 19, Theme.Ink, new RectangleF(20, 61, Width - 40, 29), true);
            Theme.Label(g, d.Transport ?? "Dispositivo", 11, Theme.Muted, new RectangleF(21, 93, Width - 42, 20));
            Theme.Text(g, Theme.Level(d), 44, Theme.Ink, 16, 110, true);
            if (d.Charge == ChargeState.Charging) Theme.Bolt(g, Width - 65, 123, accent, 32);
            Theme.BatteryBar(g, new RectangleF(22, 175, Width - 44, 6), d, owner.Phase);
            Theme.Label(g, Theme.Status(d), 13, d.Online ? accent : Theme.Muted, new RectangleF(20, 192, Width - 40, 22), true);
            string note = !d.Level.HasValue && d.LastLevel.HasValue ? "Última leitura: " + d.LastLevel + "% · " + d.LastLevelAt.ToLocalTime().ToString("HH:mm") : d.Source ?? "";
            Theme.Label(g, note, 10.5f, Theme.Muted, new RectangleF(20, 219, Width - 40, 22));
            if (!History) return;
            Theme.Text(g, "Últimas 24 horas", 11, Theme.Muted, 20, 255);
            var points = d.History.Where(p => (DateTime.UtcNow - p.At).TotalHours <= 24).ToArray();
            if (points.Length < 2) { Theme.Text(g, "Aguardando mais leituras", 11, Theme.Muted, 20, 287); return; }
            DateTime start = points[0].At; double span = Math.Max(60, (DateTime.UtcNow - start).TotalSeconds);
            PointF? previous = null; DateTime previousAt = DateTime.MinValue;
            using (Pen pen = new Pen(accent, 2))
            foreach (HistoryPoint point in points)
            {
                PointF current = new PointF(23 + (float)((point.At - start).TotalSeconds / span) * (Width - 47), 325 - point.Level * .43f);
                if (previous.HasValue && (point.At - previousAt).TotalMinutes < 5) g.DrawLine(pen, previous.Value, current);
                using (SolidBrush brush = new SolidBrush(accent)) g.FillEllipse(brush, current.X - 2, current.Y - 2, 4, 4);
                previous = current; previousAt = point.At;
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) tips.Dispose(); base.Dispose(disposing); }
    }
    internal sealed class DeviceGrid : Panel
    {
        readonly TrayApplication owner;
        readonly Dictionary<string, DeviceTile> tiles = new Dictionary<string, DeviceTile>();
        public bool History;
        public DeviceGrid(TrayApplication owner) { this.owner = owner; AutoScroll = true; BackColor = Theme.Background; DoubleBuffered = true; Resize += (s, e) => RefreshDevices(); }
        public void RefreshDevices()
        {
            DeviceView[] devices = owner.Devices ?? new DeviceView[0];
            foreach (string id in tiles.Keys.Where(id => !devices.Any(d => d.Id == id)).ToArray()) { tiles[id].Dispose(); tiles.Remove(id); }
            int columns = ClientSize.Width >= 700 ? 2 : 1, gap = 14, width = Math.Max(280, (ClientSize.Width - 22 - gap * (columns - 1)) / columns), height = History ? 345 : 254;
            Point scroll = AutoScrollPosition;
            for (int i = 0; i < devices.Length; i++)
            {
                DeviceTile tile;
                if (!tiles.TryGetValue(devices[i].Id, out tile)) { tile = new DeviceTile(owner); tiles.Add(devices[i].Id, tile); Controls.Add(tile); }
                tile.SetBounds(i % columns * (width + gap) + scroll.X, i / columns * (height + gap) + scroll.Y, width, height); tile.Update(devices[i], History);
            }
            AutoScrollMinSize = new Size(0, ((devices.Length + columns - 1) / columns) * (height + gap)); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); if (tiles.Count > 0) return;
            Theme.Text(e.Graphics, "Nenhum dispositivo visível por enquanto", 19, Theme.Ink, 18, 35, true);
            Theme.Text(e.Graphics, "Conecte ou emparelhe seus aparelhos no Windows e clique em Atualizar.", 12, Theme.Muted, 18, 76);
            Theme.Text(e.Graphics, "Aparelhos ocultos podem ser reativados em Personalizar.", 12, Theme.Muted, 18, 104);
        }
    }
    internal sealed class Dashboard : Form
    {
        readonly TrayApplication owner;
        readonly DeviceGrid grid;
        readonly System.Windows.Forms.Timer animation;
        readonly Button refresh, history, hide, customize, notifications;
        readonly CheckBox low, full, startup;
        bool loading;
        public Dashboard(TrayApplication owner)
        {
            this.owner = owner; Text = Program.Title; BackColor = Theme.Background; ForeColor = Theme.Ink; Font = new Font("Segoe UI", 10);
            MinimumSize = new Size(780, 560); ClientSize = new Size(850, 680); StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; Icon = Theme.Icon(Theme.Mint, null, false);
            grid = new DeviceGrid(owner); Controls.Add(grid);
            refresh = Theme.Button("Atualizar", true, (s, e) => owner.Refresh());
            history = Theme.Button("Ver histórico", false, (s, e) => { grid.History = !grid.History; history.Text = grid.History ? "Ocultar histórico" : "Ver histórico"; grid.RefreshDevices(); });
            hide = Theme.Button("Recolher", false, (s, e) => Hide());
            customize = Theme.Button("Personalizar", false, (s, e) => owner.OpenSettings());
            notifications = Theme.Button("Avisos", false, (s, e) => owner.OpenNotificationHistory(this));
            low = new CheckBox { Text = "Bateria baixa", AutoSize = true, ForeColor = Theme.Muted };
            full = new CheckBox { Text = "Carga completa (100%)", AutoSize = true, ForeColor = Theme.Muted };
            startup = new CheckBox { Text = "Iniciar com o Windows", AutoSize = true, ForeColor = Theme.Muted };
            low.CheckedChanged += (s, e) => { if (!loading) { owner.Settings.Alerts = low.Checked; owner.SaveSettings(); } };
            full.CheckedChanged += (s, e) => { if (!loading) { owner.Settings.FullAlerts = full.Checked; owner.SaveSettings(); } };
            startup.CheckedChanged += (s, e) => { if (!loading && !owner.SetStartup(startup.Checked)) RefreshState(); };
            Controls.AddRange(new Control[] { refresh, history, hide, customize, notifications, low, full, startup });
            FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
            Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) { Hide(); WindowState = FormWindowState.Normal; } LayoutControls(); };
            HandleCreated += (s, e) => Theme.DarkTitle(this);
            animation = new System.Windows.Forms.Timer { Interval = 50 }; animation.Tick += (s, e) => { if (Visible && owner.ShouldAnimate) foreach (Control tile in grid.Controls) tile.Invalidate(); };
            VisibleChanged += (s, e) => { if (Visible) animation.Start(); else animation.Stop(); };
            LayoutControls(); RefreshState();
        }
        void LayoutControls()
        {
            if (grid == null) return;
            int w = ClientSize.Width, bottom = ClientSize.Height;
            grid.SetBounds(24, 110, w - 48, Math.Max(180, bottom - 260));
            low.Location = new Point(28, bottom - 130); full.Location = new Point(228, bottom - 130); startup.Location = new Point(500, bottom - 130);
            refresh.SetBounds(27, bottom - 60, 126, 37); history.SetBounds(163, bottom - 60, 146, 37); customize.SetBounds(319, bottom - 60, 141, 37); notifications.SetBounds(470, bottom - 60, 126, 37); hide.SetBounds(ClientSize.Width - 160, bottom - 60, 133, 37);
        }
        public void RefreshState()
        {
            loading = true; low.Checked = owner.Settings.Alerts; full.Checked = owner.Settings.FullAlerts; startup.Checked = owner.IsStartupEnabled(); loading = false;
            AccessibleName = "BateriaHub. " + owner.Summary; grid.RefreshDevices(); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); Graphics g = e.Graphics; Theme.Prepare(g);
            Theme.Text(g, "Seus dispositivos", 28, Theme.Ink, 25, 22, true);
            Theme.Label(g, (owner.Devices == null ? 0 : owner.Devices.Length) + " visíveis · " + owner.DiscoveryHint, 12, Theme.Muted, new RectangleF(27, 69, ClientSize.Width - 54, 25));
            string note = owner.Paused ? "Avisos pausados. O monitoramento continua." : String.IsNullOrEmpty(owner.ErrorHint) ? "Sem porcentagem? O dispositivo foi detectado, mas o driver pode não informar a bateria." : owner.ErrorHint;
            Theme.Label(g, note, 11.5f, Theme.Muted, new RectangleF(27, ClientSize.Height - 96, ClientSize.Width - 54, 25));
        }
        protected override void Dispose(bool disposing) { if (disposing) { animation.Dispose(); Icon.Dispose(); } base.Dispose(disposing); }
    }
}
