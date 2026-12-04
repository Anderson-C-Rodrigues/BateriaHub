using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BateriaHub
{
    internal sealed class Dashboard : Form
    {
        readonly TrayApplication owner;
        readonly System.Windows.Forms.Timer animation;
        readonly Button refresh, history, hide, customize, notifications;
        readonly CheckBox low, full, startup;
        readonly ToolTip tips = new ToolTip();
        bool expanded, loading;
        public Dashboard(TrayApplication owner)
        {
            this.owner = owner; Text = Program.Title; BackColor = Theme.Background; ForeColor = Theme.Ink;
            Font = new Font("Segoe UI", 10); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(820, 530); StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; Icon = Theme.Icon(Theme.Mint, null, false);
            refresh = Theme.Button("Atualizar", true, (s, e) => owner.Refresh());
            history = Theme.Button("Ver histórico", false, (s, e) => { expanded = !expanded; history.Text = expanded ? "Ocultar histórico" : "Ver histórico"; ClientSize = new Size(820, expanded ? 675 : 530); LayoutControls(); Invalidate(); });
            hide = Theme.Button("Recolher", false, (s, e) => Hide());
            customize = Theme.Button("Personalizar", false, (s, e) => owner.OpenSettings());
            notifications = Theme.Button("Avisos", false, (s, e) => owner.OpenNotificationHistory(this));
            Button editHeadset = Theme.Button("Editar", false, (s, e) => owner.OpenSettings("g321")); editHeadset.SetBounds(317, 130, 63, 27);
            Button editMouse = Theme.Button("Editar", false, (s, e) => owner.OpenSettings("m900")); editMouse.SetBounds(712, 130, 63, 27);
            loading = true;
            low = new CheckBox { Text = "Bateria baixa", Checked = owner.Settings.Alerts, AutoSize = true, ForeColor = Theme.Muted };
            full = new CheckBox { Text = "Carga completa (100%)", Checked = owner.Settings.FullAlerts, AutoSize = true, ForeColor = Theme.Muted };
            startup = new CheckBox { Text = "Iniciar com o Windows", Checked = owner.IsStartupEnabled(), AutoSize = true, ForeColor = Theme.Muted };
            low.CheckedChanged += (s, e) => { if (!loading) { owner.Settings.Alerts = low.Checked; owner.SaveSettings(); } };
            full.CheckedChanged += (s, e) => { if (!loading) { owner.Settings.FullAlerts = full.Checked; owner.SaveSettings(); } };
            startup.CheckedChanged += (s, e) => { if (!loading && !owner.SetStartup(startup.Checked)) { loading = true; startup.Checked = !startup.Checked; loading = false; } };
            Controls.AddRange(new Control[] { refresh, history, hide, customize, notifications, editHeadset, editMouse, low, full, startup }); loading = false;
            tips.SetToolTip(full, "Mostra um aviso na tela ao chegar a 100%, mesmo sem o painel aberto. Não repete o aviso até um novo ciclo de carga.");
            tips.SetToolTip(low, "Ativa os avisos de bateria baixa. Escolha o limite de cada dispositivo em Personalizar > Avisos.");
            FormClosing += (s, e) => { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
            Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) { Hide(); WindowState = FormWindowState.Normal; } };
            HandleCreated += (s, e) => Theme.DarkTitle(this);
            animation = new System.Windows.Forms.Timer { Interval = 40 }; animation.Tick += (s, e) => { if (Visible && owner.ShouldAnimate) Invalidate(); };
            VisibleChanged += (s, e) => { if (Visible) animation.Start(); else animation.Stop(); };
            LayoutControls(); RefreshState();
        }
        void LayoutControls()
        {
            int extra = expanded ? 145 : 0;
            low.Location = new Point(28, 401 + extra); full.Location = new Point(250, 401 + extra); startup.Location = new Point(520, 401 + extra);
            refresh.SetBounds(27, 469 + extra, 138, 37); history.SetBounds(177, 469 + extra, 154, 37); hide.SetBounds(655, 469 + extra, 138, 37);
            customize.SetBounds(343, 469 + extra, 148, 37); notifications.SetBounds(503, 469 + extra, 140, 37);
        }
        public void RefreshState()
        {
            loading = true; low.Checked = owner.Settings.Alerts; full.Checked = owner.Settings.FullAlerts; startup.Checked = owner.IsStartupEnabled(); loading = false;
            AccessibleName = "BateriaHub. " + owner.Summary; Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); Graphics g = e.Graphics; Theme.Prepare(g);
            Theme.Text(g, "Seu setup", 29, Theme.Ink, 25, 24, true);
            Theme.Text(g, "As baterias em dia. A janela, só quando você quiser.", 15, Theme.Muted, 27, 66);
            Theme.Text(g, "BateriaHub", 14, Theme.Mint, 703, 35, true);
            if (owner.Devices == null) return;
            DrawCard(g, owner.Devices[0], 27); DrawCard(g, owner.Devices[1], 422);
            int extra = expanded ? 145 : 0;
            if (expanded) DrawHistory(g);
            using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, 28, 370 + extra, 792, 370 + extra);
            Theme.Text(g, "Avisos na tela", 14, Theme.Ink, 26, 376 + extra, true);
            string note = owner.Paused ? "Avisos pausados até " + owner.Settings.SnoozeUntilUtc.ToLocalTime().ToString("HH:mm") + ". O monitoramento continua." : String.IsNullOrEmpty(owner.ErrorHint) ? "Personalize cores, nomes, ícones e limites de aviso para deixar o setup do seu jeito." : owner.ErrorHint;
            Theme.Text(g, note, 12.5f, Theme.Muted, 27, 438 + extra);
        }
        void DrawCard(Graphics g, DeviceView d, float x)
        {
            float y = 110; Color accent = Theme.Accent(d);
            Theme.Box(g, new RectangleF(x, y, 371, 239), Theme.Surface, Theme.Border, 15);
            Theme.Device(g, d, x + 19, y + 17, accent);
            Theme.Label(g, d.Name, 20, Theme.Ink, new RectangleF(x + 20, y + 64, 329, 29), true);
            Theme.Text(g, d.Id == "g321" ? "LIGHTSPEED" : "SEM FIO · 2,4 GHz", 12, Theme.Muted, x + 21, y + 93);
            Theme.Text(g, Theme.Level(d), 51, Theme.Ink, x + 15, y + 111, true);
            if (d.Charge == ChargeState.Charging) Theme.Bolt(g, x + 292, y + 121, accent, 37);
            else if (d.Charge == ChargeState.Full) Theme.Text(g, "✓", 30, accent, x + 307, y + 121, true);
            Theme.BatteryBar(g, new RectangleF(x + 22, y + 176, 327, 6), d, owner.Phase);
            string status = Theme.Status(d);
            Theme.Text(g, status, 14, d.Online ? accent : Theme.Muted, x + 20, y + 196, true);
            if (!d.Level.HasValue && d.LastLevel.HasValue) Theme.Text(g, "Última: " + d.LastLevel + "%", 12, Theme.Muted, x + 238, y + 199);
        }
        void DrawHistory(Graphics g)
        {
            Theme.Text(g, "Últimas 24 horas", 14, Theme.Ink, 28, 369, true);
            Theme.Label(g, owner.Devices[0].Name, 12, Theme.Accent(owner.Devices[0]), new RectangleF(435, 372, 165, 20)); Theme.Label(g, owner.Devices[1].Name, 12, Theme.Accent(owner.Devices[1]), new RectangleF(622, 372, 171, 20));
            var points = owner.Devices.SelectMany(d => d.History).Where(p => (DateTime.UtcNow - p.At).TotalHours < 24).ToArray();
            if (points.Length < 2) { Theme.Text(g, "O histórico aparece conforme as leituras chegam.", 14, Theme.Muted, 28, 419); return; }
            DateTime start = points.Min(p => p.At), end = DateTime.UtcNow;
            double span = Math.Max(60, (end - start).TotalSeconds);
            float left = 66, top = 403, right = 789, bottom = 479;
            using (Pen p = new Pen(Theme.Border)) { g.DrawLine(p, left, top, right, top); g.DrawLine(p, left, bottom, right, bottom); }
            Theme.Text(g, "100%", 11, Theme.Muted, 28, top - 5); Theme.Text(g, "0%", 11, Theme.Muted, 39, bottom - 9);
            foreach (DeviceView d in owner.Devices)
            {
                HistoryPoint previous = null; PointF previousPoint = PointF.Empty;
                using (Pen pen = new Pen(Theme.Accent(d), 2)) using (SolidBrush brush = new SolidBrush(pen.Color))
                foreach (HistoryPoint point in d.History.Where(p => p.At >= start))
                {
                    PointF current = new PointF(left + (float)((point.At - start).TotalSeconds / span) * (right - left), bottom - point.Level / 100f * (bottom - top));
                    if (previous != null && (point.At - previous.At).TotalMinutes < 5) g.DrawLine(pen, previousPoint, current);
                    g.FillEllipse(brush, current.X - 2, current.Y - 2, 4, 4); previous = point; previousPoint = current;
                }
            }
            Theme.Text(g, start.ToLocalTime().ToString("HH:mm"), 11, Theme.Muted, left, 486); Theme.Text(g, "agora", 11, Theme.Muted, right - 33, 486);
        }
        protected override void Dispose(bool disposing) { if (disposing) { animation.Dispose(); tips.Dispose(); Icon.Dispose(); } base.Dispose(disposing); }
    }
}
