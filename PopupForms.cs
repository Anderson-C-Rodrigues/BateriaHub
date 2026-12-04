using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BateriaHub
{
    internal sealed class TrayFlyout : Form
    {
        readonly TrayApplication owner;
        readonly System.Windows.Forms.Timer animation;
        readonly Button previous, next;
        int page;
        public TrayFlyout(TrayApplication owner)
        {
            this.owner = owner; Text = "BateriaHub · Resumo"; AccessibleName = Text;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; BackColor = Theme.Background;
            ClientSize = new Size(370, 378); DoubleBuffered = true;
            Button panel = Theme.Button("Abrir painel", true, (s, e) => { Hide(); owner.OpenPanel(); }); panel.SetBounds(18, 323, 164, 37);
            Button refresh = Theme.Button("Atualizar", false, (s, e) => owner.Refresh()); refresh.SetBounds(194, 323, 158, 37);
            previous = Theme.Button("‹ Anterior", false, (s, e) => { page--; RefreshState(); }); previous.SetBounds(18, 275, 113, 32);
            next = Theme.Button("Próximos ›", false, (s, e) => { page++; RefreshState(); }); next.SetBounds(239, 275, 113, 32);
            Button close = Theme.Button("×", false, (s, e) => Hide()); close.SetBounds(318, 15, 34, 30); close.AccessibleName = "Recolher resumo";
            Controls.AddRange(new Control[] { panel, refresh, close, previous, next });
            Deactivate += (s, e) => Hide();
            animation = new System.Windows.Forms.Timer { Interval = 50 }; animation.Tick += (s, e) => { if (Visible && owner.ShouldAnimate) Invalidate(); };
            VisibleChanged += (s, e) => { if (Visible) animation.Start(); else animation.Stop(); };
        }
        public void Open()
        {
            RefreshState();
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(work.Right - Width - 12, work.Bottom - Height - 12);
            Theme.Open(this); Invalidate();
        }
        public void RefreshState()
        {
            int count = owner.Devices == null ? 0 : owner.Devices.Length;
            page = Math.Max(0, Math.Min(page, Math.Max(0, (count - 1) / 2)));
            previous.Enabled = page > 0; next.Enabled = (page + 1) * 2 < count; Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); Graphics g = e.Graphics; Theme.Prepare(g);
            Theme.Box(g, new RectangleF(1, 1, Width - 2, Height - 2), Theme.Background, Theme.Border, 14);
            Theme.Text(g, "BateriaHub", 21, Theme.Ink, 18, 18, true);
            Theme.Text(g, owner.Paused ? "Avisos pausados · monitoramento ativo" : "Monitorando em segundo plano", 13, Theme.Muted, 19, 50);
            DeviceView[] devices = owner.Devices;
            if (devices == null) return;
            if (devices.Length == 0) Theme.Text(g, "Conecte seus aparelhos e atualize.", 14, Theme.Muted, 24, 135);
            for (int i = 0; i < Math.Min(2, devices.Length - page * 2); i++)
            {
                DeviceView d = devices[page * 2 + i]; float y = 82 + i * 92;
                Theme.Box(g, new RectangleF(17, y, 336, 81), Theme.Surface, Theme.Surface, 10);
                Theme.Device(g, d, 27, y + 14, Theme.Accent(d));
                Theme.Label(g, d.Name, 15, Theme.Ink, new RectangleF(72, y + 10, 190, 23), true);
                Theme.Label(g, Theme.Status(d), 12, d.Online ? Theme.Accent(d) : Theme.Muted, new RectangleF(72, y + 34, 190, 23));
                Theme.Text(g, Theme.Level(d), 25, Theme.Ink, 267, y + 12, true);
                if (d.Charge == ChargeState.Charging) Theme.Bolt(g, 252, y + 17, Theme.Accent(d), 22);
                Theme.BatteryBar(g, new RectangleF(73, y + 62, 259, 5), d, owner.Phase);
            }
            Theme.Text(g, (page + 1) + " / " + Math.Max(1, (devices.Length + 1) / 2), 12, Theme.Muted, 159, 282);
            AccessibleName = "BateriaHub. " + owner.Summary;
        }
        protected override void Dispose(bool disposing) { if (disposing) animation.Dispose(); base.Dispose(disposing); }
    }

    internal sealed class ToastForm : Form
    {
        readonly BatteryAlert alert;
        readonly System.Windows.Forms.Timer timer;
        readonly DateTime opened = DateTime.UtcNow;
        readonly int targetY, entrance;
        readonly Rectangle workArea;
        readonly float scale;
        public ToastForm(BatteryAlert alert)
        {
            this.alert = alert; Text = alert.Title; AccessibleName = alert.Title + ". " + alert.Message;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; BackColor = Theme.Background;
            AutoScaleMode = AutoScaleMode.None;
            workArea = NotificationLayout.WorkArea(alert.Monitor);
            Rectangle bounds = NotificationLayout.Bounds(workArea, alert.Position, alert.ScalePercent);
            ClientSize = bounds.Size; DoubleBuffered = true;
            scale = Math.Min(ClientSize.Width / (float)NotificationLayout.BaseWidth, ClientSize.Height / (float)NotificationLayout.BaseHeight);
            targetY = bounds.Y; entrance = NotificationLayout.EntranceOffset(alert.Position, (int)(22 * scale));
            Location = new Point(bounds.X, AnimatedY(alert.Animate ? entrance : 0)); Opacity = alert.Animate ? 0 : 1;
            Button close = Theme.Button("×", false, (s, e) => Close()); close.SetBounds((int)(345 * scale), (int)(11 * scale), Math.Max(24, (int)(28 * scale)), Math.Max(24, (int)(27 * scale))); close.Font = new Font("Segoe UI", Math.Max(8, 10 * scale)); close.AccessibleName = "Dispensar notificação"; Controls.Add(close);
            timer = new System.Windows.Forms.Timer { Interval = alert.Animate ? 25 : 250 };
            timer.Tick += (s, e) => { double age = (DateTime.UtcNow - opened).TotalSeconds; if (age >= Math.Max(4, Math.Min(20, alert.Seconds))) { Close(); return; } if (alert.Animate) { Opacity = Math.Min(1, age / .2); Top = AnimatedY((int)(entrance * Math.Max(0, 1 - age / .2))); } }; timer.Start();
        }
        int AnimatedY(int offset) { return Math.Max(workArea.Top, Math.Min(targetY + offset, workArea.Bottom - Height)); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000080; return p; } }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); Graphics g = e.Graphics; Theme.Prepare(g);
            g.ScaleTransform(scale, scale);
            Theme.Box(g, new RectangleF(1, 1, NotificationLayout.BaseWidth - 2, NotificationLayout.BaseHeight - 2), Theme.Background, Theme.Border, 13);
            Color accent = alert.Style == null ? (alert.Full ? Theme.Mint : Theme.Amber) : Theme.VisibleColor(alert.Style.Color);
            Theme.Box(g, new RectangleF(17, 23, 43, 43), Theme.Surface, Theme.Surface, 12);
            if (alert.Style == null) Theme.Bolt(g, 27, 30, accent, 29); else Theme.Device(g, alert.Style, 21, 26, accent);
            Theme.Text(g, alert.Title, 18, Theme.Ink, 73, 20, true);
            Theme.Wrap(g, alert.Message, 14, Theme.Muted, new RectangleF(74, 48, 258, 55));
            Theme.Text(g, "BateriaHub", 11, Theme.Muted, 18, 99);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }
    internal sealed class ToastQueue : IDisposable
    {
        readonly Queue<BatteryAlert> pending = new Queue<BatteryAlert>();
        ToastForm current;
        bool stopped;
        public void Show(BatteryAlert alert) { if (stopped) return; pending.Enqueue(alert); Next(); }
        void Next()
        {
            if (stopped || current != null || pending.Count == 0) return;
            current = new ToastForm(pending.Dequeue());
            current.FormClosed += (s, e) => { Form old = current; current = null; if (old != null) old.Dispose(); Next(); };
            Theme.ShowNotification(current);
        }
        public void Dispose() { stopped = true; pending.Clear(); if (current != null) current.Close(); }
    }
}
