using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BateriaHub
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(16, 20, 28), Surface = Color.FromArgb(25, 31, 42), Border = Color.FromArgb(42, 51, 65);
        public static readonly Color Ink = Color.FromArgb(237, 244, 248), Muted = Color.FromArgb(154, 169, 185), Mint = Color.FromArgb(112, 230, 184), Blue = Color.FromArgb(134, 185, 255), Amber = Color.FromArgb(255, 192, 112);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        public static void DarkTitle(Form form) { try { int enabled = 1; DwmSetWindowAttribute(form.Handle, 20, ref enabled, 4); } catch (Exception) { } }
        public static void Open(Form form)
        {
            form.Show(); form.WindowState = FormWindowState.Normal;
            // A hidden startup requested by Windows must not hide the first user-requested window.
            ShowWindow(form.Handle, 1); form.Activate();
        }
        public static void ShowNotification(Form form) { form.Show(); ShowWindow(form.Handle, 4); }
        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = radius * 2; GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static void Box(Graphics g, RectangleF r, Color fill, Color border, float radius)
        {
            using (GraphicsPath p = Round(r, radius)) using (SolidBrush b = new SolidBrush(fill)) using (Pen pen = new Pen(border)) { g.FillPath(b, p); g.DrawPath(pen, p); }
        }
        public static void Text(Graphics g, string text, float size, Color color, float x, float y, bool bold = false)
        {
            using (Font f = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, f, b, x, y);
        }
        public static void Wrap(Graphics g, string text, float size, Color color, RectangleF area)
        {
            using (Font f = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(color)) using (StringFormat format = new StringFormat { Trimming = StringTrimming.EllipsisWord }) g.DrawString(text, f, b, area, format);
        }
        public static void Label(Graphics g, string text, float size, Color color, RectangleF area, bool bold = false)
        {
            using (Font f = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(text, f, b, area, format);
        }
        public static void Prepare(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit; }
        public static Color VisibleColor(Color c)
        {
            if ((c.R * 299 + c.G * 587 + c.B * 114) / 1000 >= 105) return c;
            return Color.FromArgb((int)(c.R * .45 + 140), (int)(c.G * .45 + 140), (int)(c.B * .45 + 140));
        }
        public static Color Accent(DeviceView d) { return VisibleColor(d.Style == null ? (d.Id == "g321" ? Mint : Blue) : d.Style.Color); }
        public static string Level(DeviceView d) { return d.Level.HasValue ? d.Level.Value + "%" : "—"; }
        public static string Status(DeviceView d)
        {
            if (!String.IsNullOrEmpty(d.Status)) return d.Status;
            if (!d.Online) return d.Receiver ? "Em repouso ou desligado" : "Sem receptor USB";
            if (d.Charge == ChargeState.Full) return "Carga completa";
            if (d.Charge == ChargeState.Charging) return d.ChargingEstimated ? "Carregando · estimado" : "Carregando";
            return d.Id == "g321" ? "Conectado" : "Em uso";
        }
        public static Button Button(string text, bool primary, EventHandler click)
        {
            Button b = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = primary ? Mint : Surface, ForeColor = primary ? Background : Ink, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10), TabStop = true };
            b.FlatAppearance.BorderColor = Border; b.FlatAppearance.BorderSize = primary ? 0 : 1; b.Click += click; return b;
        }
        public static void Device(Graphics g, string id, float x, float y, Color color)
        {
            Device(g, DeviceStyle.Default(id), x, y, color);
        }
        public static void Device(Graphics g, DeviceView view, float x, float y, Color color)
        {
            Device(g, view.Style ?? DeviceStyle.Default(view.Id), x, y, color);
        }
        public static void Device(Graphics g, DeviceStyle style, float x, float y, Color color)
        {
            Image custom = IconAssets.Get(style.IconFile);
            if (custom != null) { g.DrawImage(custom, x, y, 35, 35); return; }
            using (Pen p = new Pen(color, 2))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                string key = style.IconKey;
                if (key == "headset") { g.DrawArc(p, x + 3, y + 3, 26, 28, 180, 180); g.DrawRectangle(p, x + 2, y + 18, 6, 12); g.DrawRectangle(p, x + 24, y + 18, 6, 12); g.DrawLine(p, x + 26, y + 32, x + 17, y + 34); }
                else if (key == "mouse") { using (GraphicsPath path = Round(new RectangleF(x + 7, y + 1, 21, 34), 10)) g.DrawPath(p, path); g.DrawLine(p, x + 17.5f, y + 4, x + 17.5f, y + 11); g.DrawLine(p, x + 8, y + 15, x + 27, y + 15); }
                else if (key == "keyboard") { g.DrawRectangle(p, x + 1, y + 8, 32, 21); for (int row = 0; row < 2; row++) for (int col = 0; col < 5; col++) g.DrawRectangle(p, x + 5 + col * 5, y + 12 + row * 5, 1, 1); g.DrawLine(p, x + 9, y + 25, x + 25, y + 25); }
                else if (key == "gamepad") { using (GraphicsPath path = Round(new RectangleF(x + 1, y + 9, 32, 21), 8)) g.DrawPath(p, path); g.DrawLine(p, x + 6, y + 19, x + 14, y + 19); g.DrawLine(p, x + 10, y + 15, x + 10, y + 23); g.DrawEllipse(p, x + 23, y + 14, 2, 2); g.DrawEllipse(p, x + 26, y + 20, 2, 2); }
                else if (key == "speaker") { using (GraphicsPath path = Round(new RectangleF(x + 6, y + 2, 23, 31), 4)) g.DrawPath(p, path); g.DrawEllipse(p, x + 14, y + 7, 7, 7); g.DrawEllipse(p, x + 11, y + 18, 13, 11); }
                else if (key == "phone") { using (GraphicsPath path = Round(new RectangleF(x + 8, y + 1, 19, 33), 4)) g.DrawPath(p, path); g.DrawLine(p, x + 13, y + 5, x + 22, y + 5); g.DrawLine(p, x + 15, y + 29, x + 20, y + 29); }
                else if (key == "battery") { g.DrawRectangle(p, x + 1, y + 10, 29, 17); g.DrawLine(p, x + 33, y + 15, x + 33, y + 22); g.DrawLine(p, x + 7, y + 15, x + 7, y + 22); g.DrawLine(p, x + 13, y + 15, x + 13, y + 22); g.DrawLine(p, x + 19, y + 15, x + 19, y + 22); }
                else { PointF[] points = new PointF[10]; for (int i = 0; i < 10; i++) { double angle = -Math.PI / 2 + i * Math.PI / 5; float radius = i % 2 == 0 ? 16 : 7; points[i] = new PointF(x + 17 + (float)Math.Cos(angle) * radius, y + 18 + (float)Math.Sin(angle) * radius); } g.DrawPolygon(p, points); }
            }
        }
        public static Icon DeviceIcon(DeviceView device)
        {
            using (Bitmap bitmap = new Bitmap(32, 32)) using (Graphics g = Graphics.FromImage(bitmap))
            {
                Prepare(g); Color accent = device.Online ? Accent(device) : Muted;
                using (Pen track = new Pen(Border, 2)) g.DrawEllipse(track, 1.5f, 1.5f, 29, 29);
                if (device.Level.HasValue && device.Level > 0) using (Pen level = new Pen(accent, 2.1f)) g.DrawArc(level, 1.5f, 1.5f, 29, 29, -90, device.Level.Value * 3.6f);
                GraphicsState saved = g.Save(); g.TranslateTransform(5, 4); g.ScaleTransform(.64f, .64f); Device(g, device, 0, 0, accent); g.Restore(saved);
                if (device.Charge == ChargeState.Charging) { using (SolidBrush b = new SolidBrush(Background)) g.FillEllipse(b, 19, 17, 13, 15); Bolt(g, 20, 17, accent, 15); }
                IntPtr h = bitmap.GetHicon(); try { return (Icon)System.Drawing.Icon.FromHandle(h).Clone(); } finally { DestroyIcon(h); }
            }
        }
        public static void Bolt(Graphics g, float x, float y, Color color, float size)
        {
            PointF[] points = { new PointF(x + size * .57f, y), new PointF(x + size * .12f, y + size * .57f), new PointF(x + size * .46f, y + size * .57f), new PointF(x + size * .36f, y + size), new PointF(x + size * .88f, y + size * .38f), new PointF(x + size * .55f, y + size * .38f) };
            using (SolidBrush b = new SolidBrush(color)) g.FillPolygon(b, points);
        }
        public static Icon Icon(Color color, int? level, bool charging)
        {
            using (Bitmap bitmap = new Bitmap(32, 32)) using (Graphics g = Graphics.FromImage(bitmap))
            {
                Prepare(g);
                using (Pen p = new Pen(color, 2.4f)) { g.DrawRectangle(p, 3, 8, 23, 16); g.DrawLine(p, 29, 13, 29, 19); }
                using (SolidBrush b = new SolidBrush(color)) if (level.HasValue && level > 0) g.FillRectangle(b, 6, 11, Math.Max(1, 17 * level.Value / 100), 10);
                if (charging) { using (SolidBrush b = new SolidBrush(Background)) g.FillEllipse(b, 12, 5, 17, 23); Bolt(g, 13, 5, color, 23); }
                else if (!level.HasValue) Text(g, "?", 16, color, 9, 5, true);
                IntPtr h = bitmap.GetHicon(); try { return (Icon)System.Drawing.Icon.FromHandle(h).Clone(); } finally { DestroyIcon(h); }
            }
        }
        public static void BatteryBar(Graphics g, RectangleF area, DeviceView d, double phase)
        {
            Color track = Color.FromArgb(46, 56, 70), accent = Accent(d);
            Box(g, area, track, track, 3);
            float fraction = d.Level.HasValue ? d.Level.Value / 100f : 0;
            if (fraction > 0) Box(g, new RectangleF(area.X, area.Y, Math.Max(6, area.Width * fraction), area.Height), accent, accent, 3);
            if (phase >= 0 && d.Online && d.Charge == ChargeState.Charging)
            {
                GraphicsState state = g.Save();
                using (GraphicsPath clip = Round(area, 3)) g.SetClip(clip);
                float width = area.Width * .2f;
                float x = area.X - width + (float)phase * (area.Width + width);
                using (LinearGradientBrush shine = new LinearGradientBrush(new RectangleF(x, area.Y, Math.Max(1, width), area.Height), Color.FromArgb(10, accent), Color.FromArgb(180, accent), 0f)) g.FillRectangle(shine, x, area.Y, width, area.Height);
                g.Restore(state);
            }
        }
    }
}
