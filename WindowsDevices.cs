using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace BateriaHub
{
    internal sealed class WindowsDevice
    {
        public string Key, Name, Transport = "Windows", IconKey = "battery", Source = "Windows", KnownId;
        public bool? Connected;
        public int? Level;
        public ChargeState Charge;
        public DateTime ObservedAt;
        public int Priority;
    }

    internal static class DeviceDiscovery
    {
        public static string StableId(string identity)
        {
            using (SHA256 hash = SHA256.Create()) return "win-" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(identity.Trim().ToLowerInvariant()))).Replace("-", "").Substring(0, 32).ToLowerInvariant();
        }
        public static int? Percentage(object value)
        {
            // Empty strings, booleans and sentinel values are not battery readings.
            if (!(value is byte || value is ushort || value is uint || value is ulong || value is sbyte || value is short || value is int || value is long)) return null;
            decimal number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            return number >= 0 && number <= 100 ? (int?)number : null;
        }
        public static ChargeState Charging(object value)
        {
            int? state = Percentage(value);
            return state == 1 ? ChargeState.Charging : state == 0 ? ChargeState.OnBattery : ChargeState.Unknown;
        }
        public static string Known(string hardware)
        {
            string h = (hardware ?? "").ToUpperInvariant();
            if (h.Contains("VID_046D&PID_0B39")) return "g321";
            if (h.Contains("VID_1D57&PID_FA65") || h.Contains("VID_1D57&PID_FA60")) return "m900";
            return null;
        }
        public static string IconFor(string categories)
        {
            string c = (categories ?? "").ToLowerInvariant();
            if (c.Contains("head") || c.Contains("headset")) return "headset";
            if (c.Contains("keyboard")) return "keyboard";
            if (c.Contains("mouse")) return "mouse";
            if (c.Contains("gaming")) return "gamepad";
            if (c.Contains("phone")) return "phone";
            if (c.Contains("audio")) return "speaker";
            return "battery";
        }
        public static bool Relevant(string categories, bool bluetooth, int? battery)
        {
            string c = (categories ?? "").ToLowerInvariant();
            if (c.Contains("computer.") || c.Contains("display.") || c.Contains("printer") || c.Contains("storage")) return false;
            return bluetooth || battery.HasValue;
        }
        public static bool ShowTrayDevice(DeviceView device)
        {
            if (device == null || !device.Receiver || (device.Style != null && device.Style.Hidden)) return false;
            // Known wireless USB integrations remain available while the device sleeps.
            if (device.Id == "g321" || device.Id == "m900") return true;
            return device.Online && (device.Level.HasValue || device.Charge == ChargeState.Charging || device.Charge == ChargeState.Full);
        }
        public static string Container(string value)
        {
            Guid id;
            if (!Guid.TryParse(value, out id) || id == Guid.Empty || id == new Guid("00000000-0000-0000-ffff-ffffffffffff")) return null;
            return id.ToString("D");
        }
    }

    // COM enumeration is isolated from HID I/O and the UI. A slow Windows property
    // provider cannot stop the supported USB readers or create overlapping scans.
    internal sealed class WindowsDeviceSource : IDisposable
    {
        readonly object gate = new object();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread worker;
        volatile bool stopped;
        WindowsDevice[] devices = new WindowsDevice[0];
        public int Revision { get; private set; }
        public string Error { get; private set; }
        public WindowsDeviceSource()
        {
            worker = new Thread(Work) { IsBackground = true, Name = "Windows device discovery" };
            worker.SetApartmentState(ApartmentState.STA); worker.Start();
        }
        public WindowsDevice[] Snapshot(out int revision, out string error)
        {
            lock (gate) { revision = Revision; error = Error; return devices.ToArray(); }
        }
        public void Refresh() { wake.Set(); }
        void Work()
        {
            try
            {
                while (!stopped)
                {
                    Dictionary<string, WindowsDevice> found = new Dictionary<string, WindowsDevice>();
                    List<string> errors = new List<string>();
                    try { found = WindowsPnp.Read(); } catch (Exception) { errors.Add("A leitura das propriedades dos dispositivos do Windows falhou."); }
                    try { ReadShell(found); } catch (Exception) { errors.Add("O catálogo de dispositivos do Windows está indisponível."); }
                    lock (gate)
                    {
                        if (!stopped) { foreach (WindowsDevice record in found.Values) record.ObservedAt = DateTime.UtcNow; devices = found.Values.ToArray(); Revision++; Error = String.Join(" ", errors); }
                    }
                    if (stopped) break;
                    wake.WaitOne(30000);
                }
            }
            finally { wake.Dispose(); }
        }
        static object Call(object target, string member, BindingFlags flags, params object[] arguments)
        {
            return target.GetType().InvokeMember(member, flags, null, target, arguments, CultureInfo.InvariantCulture);
        }
        static object Property(object item, string name)
        {
            try { return Call(item, "ExtendedProperty", BindingFlags.InvokeMethod, name); }
            catch (TargetInvocationException) { return null; }
        }
        static void Release(object value) { if (value != null && Marshal.IsComObject(value)) Marshal.FinalReleaseComObject(value); }
        static string Text(object value)
        {
            Array array = value as Array;
            return array == null ? Convert.ToString(value, CultureInfo.InvariantCulture) : String.Join(" ", array.Cast<object>().Select(v => Convert.ToString(v, CultureInfo.InvariantCulture)));
        }
        static void ReadShell(Dictionary<string, WindowsDevice> found)
        {
            object shell = null, folder = null, items = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                folder = Call(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}");
                if (folder == null) throw new InvalidOperationException();
                items = Call(folder, "Items", BindingFlags.InvokeMethod);
                int count = Convert.ToInt32(Call(items, "Count", BindingFlags.GetProperty));
                for (int i = 0; i < count; i++)
                {
                    object item = null;
                    try
                    {
                        item = Call(items, "Item", BindingFlags.InvokeMethod, i);
                        string key = DeviceDiscovery.Container(Text(Property(item, "System.Devices.ContainerId")));
                        if (key == null) continue;
                        WindowsDevice prior; found.TryGetValue(key, out prior);
                        if (prior != null && prior.KnownId != null) continue;
                        string categories = Text(Property(item, "System.Devices.CategoryIds"));
                        int? level = DeviceDiscovery.Percentage(Property(item, "System.Devices.BatteryLife"));
                        bool bluetooth = prior != null && prior.Transport == "Bluetooth";
                        if (!DeviceDiscovery.Relevant(categories, bluetooth, level ?? (prior == null ? null : prior.Level))) continue;
                        object connected = Property(item, "System.Devices.Connected");
                        if (prior == null && connected is bool && !(bool)connected) continue;
                        WindowsDevice record = prior ?? new WindowsDevice { Key = key, Transport = "USB / Windows" };
                        record.Name = DeviceStyle.CleanName(Text(Call(item, "Name", BindingFlags.GetProperty)), "Dispositivo");
                        record.Connected = connected is bool ? (bool?)connected : null;
                        record.IconKey = DeviceDiscovery.IconFor(categories);
                        if (level.HasValue) { record.Level = level; record.Source = "Windows · bateria do dispositivo"; }
                        record.Charge = DeviceDiscovery.Charging(Property(item, "System.Devices.ChargingState"));
                        found[key] = record;
                    }
                    catch (TargetInvocationException) { /* One inaccessible device does not discard the catalog. */ }
                    finally { Release(item); }
                }
            }
            finally { Release(items); Release(folder); Release(shell); }
        }
        public void Dispose() { stopped = true; wake.Set(); worker.Join(1500); }
    }

    internal static class WindowsPnp
    {
        [StructLayout(LayoutKind.Sequential)] internal struct DeviceInfo { public int Size; public Guid ClassGuid; public uint DevInst; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] struct PropertyKey
        {
            public Guid Format; public uint Id;
            public PropertyKey(string format, uint id) { Format = new Guid(format); Id = id; }
        }
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr SetupDiGetClassDevs(IntPtr guid, IntPtr enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInfo(IntPtr set, uint index, ref DeviceInfo data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SetupDiGetDevicePropertyW(IntPtr set, ref DeviceInfo data, ref PropertyKey key, out uint type, byte[] buffer, uint size, out uint required, uint flags);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SetupDiGetDeviceInstanceId(IntPtr set, ref DeviceInfo data, StringBuilder value, uint size, out uint required);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        static readonly PropertyKey ContainerKey = new PropertyKey("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C", 2);
        static readonly PropertyKey NameKey = new PropertyKey("A45C254E-DF1C-4EFD-8020-67D146A850E0", 14);
        static readonly PropertyKey DescriptionKey = new PropertyKey("A45C254E-DF1C-4EFD-8020-67D146A850E0", 2);
        static readonly PropertyKey BatteryKey = new PropertyKey("49CD1F76-5626-4B17-A4E8-18B4AA1A2213", 10);
        // Optional Bluetooth driver property used by Windows Settings. It is not a
        // documented public contract; missing/changed properties yield no reading.
        static readonly PropertyKey BluetoothBatteryKey = new PropertyKey("104EA319-6EE2-4701-BD47-8DDBF425BBE5", 2);
        internal static string ContainerFor(IntPtr set, ref DeviceInfo info) { return DeviceDiscovery.Container(Get(set, ref info, ContainerKey) as string); }
        internal static string NameFor(IntPtr set, ref DeviceInfo info) { return Get(set, ref info, NameKey) as string ?? Get(set, ref info, DescriptionKey) as string ?? "Dispositivo Bluetooth"; }
        static object Get(IntPtr set, ref DeviceInfo data, PropertyKey key)
        {
            uint type, required;
            SetupDiGetDevicePropertyW(set, ref data, ref key, out type, null, 0, out required, 0);
            if (required == 0 || required > 65536) return null;
            byte[] bytes = new byte[required];
            if (!SetupDiGetDevicePropertyW(set, ref data, ref key, out type, bytes, required, out required, 0)) return null;
            if (type == 0x12) return Encoding.Unicode.GetString(bytes).TrimEnd('\0');
            if (type == 0x0D && bytes.Length == 16) return new Guid(bytes).ToString("D");
            if (type == 3 && bytes.Length == 1) return bytes[0];
            if (type == 5 && bytes.Length == 2) return BitConverter.ToUInt16(bytes, 0);
            if (type == 7 && bytes.Length == 4) return BitConverter.ToUInt32(bytes, 0);
            if (type == 6 && bytes.Length == 4) return BitConverter.ToInt32(bytes, 0);
            return null;
        }
        public static Dictionary<string, WindowsDevice> Read()
        {
            Dictionary<string, WindowsDevice> result = new Dictionary<string, WindowsDevice>();
            IntPtr set = SetupDiGetClassDevs(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 6); // PRESENT | ALLCLASSES
            if (set == new IntPtr(-1)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                for (uint i = 0; ; i++)
                {
                    DeviceInfo info = new DeviceInfo { Size = Marshal.SizeOf(typeof(DeviceInfo)) };
                    if (!SetupDiEnumDeviceInfo(set, i, ref info)) { if (Marshal.GetLastWin32Error() != 259) throw new Win32Exception(Marshal.GetLastWin32Error()); break; }
                    StringBuilder instance = new StringBuilder(2048); uint required;
                    if (!SetupDiGetDeviceInstanceId(set, ref info, instance, (uint)instance.Capacity, out required)) continue;
                    string identity = instance.ToString(), key = DeviceDiscovery.Container(Get(set, ref info, ContainerKey) as string);
                    if (key == null) continue;
                    string known = DeviceDiscovery.Known(identity);
                    bool bluetooth = identity.StartsWith("BTH", StringComparison.OrdinalIgnoreCase);
                    int? level = DeviceDiscovery.Percentage(Get(set, ref info, BatteryKey));
                    if (!level.HasValue && bluetooth) level = DeviceDiscovery.Percentage(Get(set, ref info, BluetoothBatteryKey));
                    bool bluetoothRoot = identity.StartsWith("BTHENUM\\DEV_", StringComparison.OrdinalIgnoreCase) || identity.StartsWith("BTHLE\\DEV_", StringComparison.OrdinalIgnoreCase);
                    if (known == null && !level.HasValue && !bluetoothRoot) continue;
                    WindowsDevice record;
                    if (!result.TryGetValue(key, out record)) record = new WindowsDevice { Key = key };
                    record.KnownId = known ?? record.KnownId;
                    if (bluetooth) record.Transport = "Bluetooth";
                    if (level.HasValue) { record.Level = level; record.Source = bluetooth ? "Windows · driver Bluetooth" : "Windows · bateria do dispositivo"; }
                    string name = Get(set, ref info, NameKey) as string ?? Get(set, ref info, DescriptionKey) as string;
                    if (String.IsNullOrEmpty(record.Name) || bluetoothRoot) record.Name = DeviceStyle.CleanName(name, "Dispositivo");
                    result[key] = record;
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return result;
        }
    }
}
