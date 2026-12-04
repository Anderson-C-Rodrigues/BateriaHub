using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BateriaHub
{
    internal static class NotificationLayout
    {
        public const int BaseWidth = 386, BaseHeight = 122;
        public static readonly string[] Positions = { "top-left", "top-center", "top-right", "middle-left", "center", "middle-right", "bottom-left", "bottom-center", "bottom-right" };
        public static readonly string[] PositionLabels = { "Topo esq.", "Topo centro", "Topo dir.", "Centro esq.", "Centro", "Centro dir.", "Base esq.", "Base centro", "Base dir." };
        public static readonly string[] PositionDescriptions = { "Superior esquerdo", "Superior centro", "Superior direito", "Centro esquerdo", "Centro", "Centro direito", "Inferior esquerdo", "Inferior centro", "Inferior direito" };
        public static string ValidPosition(string position) { return Positions.Contains(position) ? position : "bottom-right"; }
        public static int ValidScale(int percent) { return Math.Max(75, Math.Min(175, percent)); }
        public static Rectangle Bounds(Rectangle work, string position, int percent)
        {
            position = ValidPosition(position); int index = Array.IndexOf(Positions, position);
            int padding = Math.Min(18, Math.Max(0, Math.Min(work.Width, work.Height) / 10));
            int availableWidth = Math.Max(1, work.Width - padding * 2), availableHeight = Math.Max(1, work.Height - padding * 2);
            double scale = Math.Min(ValidScale(percent) / 100.0, Math.Min(availableWidth / (double)BaseWidth, availableHeight / (double)BaseHeight));
            int width = Math.Min(availableWidth, Math.Max(1, (int)Math.Round(BaseWidth * scale))), height = Math.Min(availableHeight, Math.Max(1, (int)Math.Round(BaseHeight * scale)));
            int column = index % 3, row = index / 3;
            int x = column == 0 ? work.Left + padding : column == 1 ? work.Left + (work.Width - width) / 2 : work.Right - width - padding;
            int y = row == 0 ? work.Top + padding : row == 1 ? work.Top + (work.Height - height) / 2 : work.Bottom - height - padding;
            return new Rectangle(x, y, width, height);
        }
        public static int EntranceOffset(string position, int distance)
        {
            int row = Array.IndexOf(Positions, ValidPosition(position)) / 3;
            return row == 0 ? -distance : row == 2 ? distance : 0;
        }
        public static string MonitorKey(string configured, string[] available, string cursor, string primary)
        {
            string fallback = available.FirstOrDefault(s => String.Equals(s, primary, StringComparison.OrdinalIgnoreCase)) ?? available.FirstOrDefault() ?? primary;
            if (configured == "cursor") return available.FirstOrDefault(s => String.Equals(s, cursor, StringComparison.OrdinalIgnoreCase)) ?? fallback;
            if (configured == "primary") return fallback;
            return available.FirstOrDefault(s => String.Equals(s, configured, StringComparison.OrdinalIgnoreCase)) ?? fallback;
        }
        public static Rectangle WorkArea(string configured)
        {
            Screen[] screens = Screen.AllScreens;
            if (screens.Length == 0) { Rectangle area = SystemInformation.VirtualScreen; return new Rectangle(area.X, area.Y, Math.Max(1, area.Width), Math.Max(1, area.Height)); }
            Screen primary = screens.FirstOrDefault(s => s.Primary) ?? screens[0];
            Screen cursor = Screen.FromPoint(Cursor.Position);
            string key = MonitorKey(configured, screens.Select(s => s.DeviceName).ToArray(), cursor.DeviceName, primary.DeviceName);
            return screens.First(s => String.Equals(s.DeviceName, key, StringComparison.OrdinalIgnoreCase)).WorkingArea;
        }
    }
    internal sealed class MonitorChoice
    {
        public string Key, Label;
        public override string ToString() { return Label; }
    }
    internal sealed class NotificationPlacementPreview : Control
    {
        public Preferences Options;
        public NotificationPlacementPreview() { DoubleBuffered = true; BackColor = Theme.Background; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); if (Options == null) return;
            Graphics g = e.Graphics; Theme.Prepare(g);
            Rectangle work = NotificationLayout.WorkArea(Options.NotificationMonitor);
            Rectangle toast = NotificationLayout.Bounds(work, Options.NotificationPosition, Options.NotificationScalePercent);
            float factor = Math.Min((Width - 28f) / work.Width, (Height - 48f) / work.Height);
            float width = work.Width * factor, height = work.Height * factor;
            float x = (Width - width) / 2, y = 13 + (Height - 48 - height) / 2;
            Theme.Box(g, new RectangleF(x, y, width, height), Theme.Surface, Theme.Border, 6);
            Color accent = Theme.VisibleColor(Options.StyleFor("g321").Color);
            Theme.Box(g, new RectangleF(x + (toast.X - work.X) * factor, y + (toast.Y - work.Y) * factor, Math.Max(2, toast.Width * factor), Math.Max(2, toast.Height * factor)), accent, accent, 2);
            Theme.Text(g, "Prévia da posição na tela", 12, Theme.Muted, 15, Height - 26);
        }
    }
}
