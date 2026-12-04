using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace BateriaHub
{
    internal sealed class AlertMemory { public bool LowSent, FullSent; }
    internal sealed class BatteryAlert
    {
        public string Title, Message;
        public bool Full;
        public DeviceStyle Style;
        public string Device;
        public int Seconds = 8;
        public bool Animate = true;
        public string Position = "bottom-right", Monitor = "cursor";
        public int ScalePercent = 100;
    }
    internal sealed class AlertPolicy
    {
        public readonly Dictionary<string, AlertMemory> Memory;
        public bool Changed;
        public AlertPolicy(Dictionary<string, AlertMemory> memory) { Memory = memory ?? new Dictionary<string, AlertMemory>(); }
        public List<BatteryAlert> Evaluate(DeviceView device, bool lowEnabled, bool fullEnabled, int threshold = 20)
        {
            threshold = Math.Max(5, Math.Min(50, threshold));
            List<BatteryAlert> alerts = new List<BatteryAlert>();
            if (!device.Online) return alerts;
            AlertMemory memory;
            if (!Memory.TryGetValue(device.Id, out memory)) { memory = new AlertMemory(); Memory[device.Id] = memory; }
            if (device.Level.HasValue && device.Level <= 95 && memory.FullSent) { memory.FullSent = false; Changed = true; }
            if ((device.Level > threshold + 5 || device.Charge == ChargeState.Full) && memory.LowSent) { memory.LowSent = false; Changed = true; }
            bool full = device.Charge == ChargeState.Full || device.Level == 100;
            if (full && fullEnabled && !memory.FullSent)
            {
                alerts.Add(new BatteryAlert { Title = "Carga completa", Message = device.Name + " chegou a 100%. Pronto para usar!", Full = true, Style = device.Style, Device = device.Name });
                memory.FullSent = true; Changed = true;
            }
            if (device.Level <= threshold && device.Level.HasValue && !device.ExternalPower && lowEnabled && !memory.LowSent)
            {
                alerts.Add(new BatteryAlert { Title = "Hora de recarregar", Message = device.Name + " está com " + device.Level + "% de bateria.", Style = device.Style, Device = device.Name });
                memory.LowSent = true; Changed = true;
            }
            return alerts;
        }
    }
    internal sealed class Preferences
    {
        public bool Alerts = true, FullAlerts = true;
        public bool SeparateTrayIcons, NotificationSound, ReduceMotion;
        public int NotificationSeconds = 8;
        public string NotificationPosition = "bottom-right", NotificationMonitor = "cursor";
        public int NotificationScalePercent = 100;
        public DateTime SnoozeUntilUtc;
        public Dictionary<string, DeviceStyle> Devices = new Dictionary<string, DeviceStyle>();
        public List<NotificationEntry> RecentAlerts = new List<NotificationEntry>();
        public Dictionary<string, AlertMemory> AlertHistory = new Dictionary<string, AlertMemory>();
        public DeviceStyle StyleFor(string id)
        {
            if (Devices == null) Devices = new Dictionary<string, DeviceStyle>();
            DeviceStyle style;
            if (!Devices.TryGetValue(id, out style) || style == null) { style = DeviceStyle.Default(id); Devices[id] = style; }
            style.Normalize(id); return style;
        }
        public DeviceStyle StyleFor(DeviceView device)
        {
            DeviceStyle style;
            if (!Devices.TryGetValue(device.Id, out style) || style == null)
            {
                style = DeviceStyle.Default(device.Id); style.Name = DeviceStyle.CleanName(device.Name, "Dispositivo");
                if (DeviceStyle.Icons.Contains(device.IconKey)) style.IconKey = device.IconKey;
                Devices[device.Id] = style;
            }
            return StyleFor(device.Id);
        }
        public void Normalize()
        {
            StyleFor("g321"); StyleFor("m900");
            foreach (string id in Devices.Keys.ToArray()) StyleFor(id);
            NotificationSeconds = Math.Max(4, Math.Min(20, NotificationSeconds));
            NotificationPosition = NotificationLayout.ValidPosition(NotificationPosition);
            NotificationScalePercent = NotificationLayout.ValidScale(NotificationScalePercent);
            if (String.IsNullOrWhiteSpace(NotificationMonitor) || NotificationMonitor.Length > 128) NotificationMonitor = "cursor";
            if (AlertHistory == null) AlertHistory = new Dictionary<string, AlertMemory>();
            foreach (string key in AlertHistory.Keys.ToArray()) if (AlertHistory[key] == null) AlertHistory.Remove(key);
            if (RecentAlerts == null) RecentAlerts = new List<NotificationEntry>();
            RecentAlerts = RecentAlerts.Where(n => n != null).Take(50).ToList();
            if (SnoozeUntilUtc > DateTime.UtcNow.AddHours(24)) SnoozeUntilUtc = DateTime.UtcNow.AddHours(1);
        }
        public Preferences Copy()
        {
            JavaScriptSerializer json = new JavaScriptSerializer();
            Preferences copy = json.Deserialize<Preferences>(json.Serialize(this)); copy.Normalize(); return copy;
        }
        public static Preferences Load(string path)
        {
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                try { if (File.Exists(candidate)) { Preferences p = new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(candidate)); if (p != null) { p.Normalize(); return p; } } }
                catch (Exception) { }
            }
            Preferences fallback = new Preferences(); fallback.Normalize(); return fallback;
        }
        public void Save(string path)
        {
            Normalize();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak"); else File.Move(temp, path);
        }
    }
}
