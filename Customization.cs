using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BateriaHub
{
    internal sealed class DeviceStyle
    {
        public string Name, ColorHex, IconKey, IconFile;
        public int LowThreshold = 20;
        public bool LowAlerts = true, FullAlerts = true, Hidden;
        public static readonly string[] Icons = { "headset", "mouse", "keyboard", "gamepad", "speaker", "phone", "battery", "star" };
        public static DeviceStyle Default(string id)
        {
            return new DeviceStyle { Name = id == "g321" ? "Logitech G321" : id == "m900" ? "DELUX M900 Pro" : "Dispositivo", ColorHex = id == "g321" ? "#70E6B8" : "#86B9FF", IconKey = id == "g321" ? "headset" : id == "m900" ? "mouse" : "battery", IconFile = "" };
        }
        public void Normalize(string id)
        {
            DeviceStyle fallback = Default(id);
            Name = CleanName(Name, fallback.Name);
            if (!ValidColor(ColorHex)) ColorHex = fallback.ColorHex;
            ColorHex = ColorHex.ToUpperInvariant();
            if (!Icons.Contains(IconKey)) IconKey = fallback.IconKey;
            if (String.IsNullOrEmpty(IconFile) || !Regex.IsMatch(IconFile, "^[a-f0-9]{32}\\.png$")) IconFile = "";
            LowThreshold = Math.Max(5, Math.Min(50, LowThreshold));
        }
        public static string CleanName(string value, string fallback)
        {
            string name = Regex.Replace(new string((value ?? "").Select(c => Char.IsControl(c) ? ' ' : c).ToArray()), "\\s+", " ").Trim();
            if (name.Length > 32) name = name.Substring(0, 32);
            if (name.Length > 0 && Char.IsHighSurrogate(name[name.Length - 1])) name = name.Substring(0, name.Length - 1);
            return name.Length == 0 ? fallback : name;
        }
        public static bool ValidColor(string value) { return value != null && Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$"); }
        [System.Web.Script.Serialization.ScriptIgnore]
        public Color Color { get { return ValidColor(ColorHex) ? Color.FromArgb(255, Color.FromArgb(Int32.Parse(ColorHex.Substring(1), NumberStyles.HexNumber))) : Theme.Mint; } }
        public DeviceStyle Copy() { return (DeviceStyle)MemberwiseClone(); }
    }

    internal static class IconAssets
    {
        public static string Root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "icons");
        static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
        public static string SafePath(string file)
        {
            return !String.IsNullOrEmpty(file) && Regex.IsMatch(file, "^[a-f0-9]{32}\\.png$") ? Path.Combine(Root, file) : null;
        }
        public static Image Get(string file)
        {
            string path = SafePath(file); if (path == null || !File.Exists(path)) return null;
            Bitmap bitmap;
            if (cache.TryGetValue(path, out bitmap)) return bitmap;
            try
            {
                if (cache.Count >= 16) { string first = cache.Keys.First(); cache[first].Dispose(); cache.Remove(first); }
                using (Image source = Image.FromFile(path)) bitmap = new Bitmap(source);
                cache[path] = bitmap; return bitmap;
            }
            catch (Exception) { return null; }
        }
        public static string Import(string sourcePath)
        {
            FileInfo info = new FileInfo(sourcePath);
            if (!info.Exists || info.Length > 5 * 1024 * 1024) throw new InvalidOperationException("Escolha uma imagem de até 5 MB.");
            string extension = info.Extension.ToLowerInvariant();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg" && extension != ".ico") throw new InvalidOperationException("Use uma imagem PNG, JPG ou ICO.");
            using (Image source = Image.FromFile(sourcePath))
            {
                if (source.Width > 4096 || source.Height > 4096 || source.Width < 1 || source.Height < 1) throw new InvalidOperationException("A imagem precisa ter até 4096 × 4096 pixels.");
                Directory.CreateDirectory(Root);
                string file = Guid.NewGuid().ToString("N") + ".png";
                using (Bitmap bitmap = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.Transparent); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    float factor = Math.Min(112f / source.Width, 112f / source.Height);
                    float width = source.Width * factor, height = source.Height * factor;
                    g.DrawImage(source, (128 - width) / 2, (128 - height) / 2, width, height);
                    bitmap.Save(SafePath(file), ImageFormat.Png);
                }
                return file;
            }
        }
        public static void Clear() { foreach (Bitmap image in cache.Values) image.Dispose(); cache.Clear(); }
    }
    internal sealed class NotificationEntry
    {
        public DateTime At;
        public string Device, Title, Message;
    }
}
