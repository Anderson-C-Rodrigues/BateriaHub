using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BateriaHub
{
    internal sealed class BatteryReading
    {
        public int? Level;
        public ChargeState Charge;
    }
    internal static class BatteryProtocols
    {
        public static int? HidPercent(uint raw, int minimum, int maximum)
        {
            if (minimum < 0 || maximum <= minimum || raw < minimum || raw > maximum) return null;
            return (int)Math.Round((raw - minimum) * 100.0 / (maximum - minimum), MidpointRounding.AwayFromZero);
        }
        public static bool AresonFrame(byte[] report, byte command, int count)
        {
            return report != null && report.Length == 17 && report[0] == 9 && report[1] == command && report[2] == 0 && report[3] == 0 && report[4] == 0 && report[5] == count && (report.Sum(v => (int)v) & 255) == 0x55;
        }
        public static BatteryReading Areson(byte[] report)
        {
            if (!AresonFrame(report, 4, 2) || report[6] > 10 || report[7] > 2) return null;
            return new BatteryReading { Level = report[6] * 10, Charge = report[7] == 0 ? ChargeState.OnBattery : ChargeState.Charging };
        }
        public static BatteryReading Sinowealth(byte[] link, byte[] status)
        {
            if (link == null || link.Length != 8 || link[0] != 5 || link[1] != 0x80 || link[2] != 1) return null;
            if (status == null || status.Length != 8 || status[0] != 5 || status[1] != 0x90 || status[2] != 0x11 || status[3] > 100) return null;
            return new BatteryReading { Level = status[3], Charge = ChargeState.Unknown };
        }
        public static bool CompxFrame(byte[] report, byte command)
        {
            return report != null && report.Length == 17 && report[0] == 8 && report[1] == command && report[2] == 0 && (report.Sum(v => (int)v) & 255) == 0x55;
        }
        public static BatteryReading Compx(byte[] report)
        {
            if (!CompxFrame(report, 4) || report[6] > 100 || report[7] > 2 || ((report[8] << 8) | report[9]) > 5000) return null;
            return new BatteryReading { Level = report[6], Charge = report[7] == 0 ? ChargeState.OnBattery : ChargeState.Charging };
        }
        public static BatteryReading Evision(byte[] report, ushort sequence)
        {
            if (report == null || report.Length != 32 || report[0] != 4 || report[1] != (byte)sequence || report[2] != (byte)(sequence >> 8) || report[3] != 0x1A || report[4] != 2 || report[5] != 0 || report[6] != 0 || report[8] > 100 || report[9] > 2) return null;
            return new BatteryReading { Level = report[8], Charge = report[9] == 0 ? ChargeState.OnBattery : ChargeState.Charging };
        }
        public static string Profile(HidInfo info)
        {
            if (info.Vendor == 0x25A7 && (info.Product == 0xFA07 || info.Product == 0xFA08) && info.InterfaceNumber == 1 && info.Page == 0xFF02 && info.Usage == 2 && info.FeatureLength == 17) return "Redragon / Areson";
            if (info.Vendor == 0x258A && info.Product == 0x002F && info.InterfaceNumber == 1 && info.Page == 0xFF00 && info.Usage == 1 && info.FeatureLength == 8 && info.InputLength == 0 && info.OutputLength == 0) return "Redragon / Sinowealth";
            if (info.Vendor == 0x320F && info.Product == 0x226F && info.Page == 0xFF1C && info.Usage == 0x92 && info.InputLength == 32 && info.OutputLength == 32) return "Redragon / Evision";
            if (info.Vendor == 0x3554 && (info.Product == 0xF55D || info.Product == 0xF5D5) && info.InterfaceNumber == 1 && info.Page == 0xFF02 && info.Usage == 2 && info.InputLength == 17 && info.OutputLength == 17) return "Redragon / Compx";
            return null;
        }
        public static WindowsDevice[] Merge(IEnumerable<WindowsDevice> records, DateTime now)
        {
            return records.Where(r => r != null && !String.IsNullOrEmpty(r.Key)).GroupBy(r => r.Key).Select(group => group.OrderByDescending(r => (now - r.ObservedAt).TotalSeconds < 75 && r.Connected == true && (r.Level.HasValue || r.Charge == ChargeState.Charging) ? 1 : 0).ThenByDescending(r => r.Priority).ThenByDescending(r => r.ObservedAt).First()).ToArray();
        }
    }
    internal sealed class BatteryField
    {
        public byte Report;
        public ushort Link;
        public int Minimum, Maximum;
        public static List<BatteryField> Read(IntPtr preparsed, ushort count)
        {
            List<BatteryField> result = new List<BatteryField>();
            count = Math.Min(count, (ushort)256);
            if (count == 0) return result;
            // HIDP_VALUE_CAPS is 72 bytes in the Windows ABI, including its union.
            IntPtr caps = Marshal.AllocHGlobal(count * 72);
            try
            {
                if (NativeHid.HidP_GetSpecificValueCaps(2, 6, 0, 0x20, caps, ref count, preparsed) != 0x110000) return result;
                for (int i = 0; i < count; i++)
                {
                    IntPtr cap = IntPtr.Add(caps, i * 72);
                    int min = Marshal.ReadInt32(cap, 40), max = Marshal.ReadInt32(cap, 44);
                    ushort bitSize = (ushort)Marshal.ReadInt16(cap, 18), reportCount = (ushort)Marshal.ReadInt16(cap, 20);
                    if (min < 0 || max <= min || bitSize == 0 || bitSize > 32 || reportCount != 1) continue;
                    result.Add(new BatteryField { Report = Marshal.ReadByte(cap, 2), Link = (ushort)Marshal.ReadInt16(cap, 6), Minimum = min, Maximum = max });
                }
            }
            finally { Marshal.FreeHGlobal(caps); }
            return result;
        }
    }
    internal sealed class PollingDeviceSource : IDisposable
    {
        readonly object gate = new object();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread worker;
        readonly Func<List<WindowsDevice>> read;
        readonly string title;
        bool stopped;
        int revision;
        WindowsDevice[] devices = new WindowsDevice[0];
        string error = "";
        public PollingDeviceSource(string title, Func<List<WindowsDevice>> read)
        {
            this.title = title; this.read = read;
            worker = new Thread(Work) { IsBackground = true, Name = title }; worker.Start();
        }
        public WindowsDevice[] Snapshot(out int currentRevision, out string currentError)
        {
            lock (gate) { currentRevision = revision; currentError = error; return devices.ToArray(); }
        }
        void Work()
        {
            try
            {
                while (!Volatile.Read(ref stopped))
                {
                    WindowsDevice[] next = new WindowsDevice[0]; string issue = "";
                    try { next = read().ToArray(); } catch (Exception) { issue = title + ": leitura indisponível."; }
                    lock (gate) { devices = next; error = issue; revision++; }
                    if (Volatile.Read(ref stopped)) break;
                    wake.WaitOne(30000);
                }
            }
            finally { wake.Dispose(); }
        }
        public void Refresh() { lock (gate) { if (!stopped) wake.Set(); } }
        public void Dispose() { lock (gate) { if (stopped) return; stopped = true; wake.Set(); } worker.Join(1200); }
    }
    internal static class HidBatteryReader
    {
        [StructLayout(LayoutKind.Sequential)] struct Overlapped { public IntPtr Internal, InternalHigh; public uint Offset, OffsetHigh; public IntPtr Event; }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadFile(SafeFileHandle handle, IntPtr data, uint length, out uint read, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteFile(SafeFileHandle handle, byte[] data, uint length, out uint written, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateEvent(IntPtr security, bool manual, bool initial, IntPtr name);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetOverlappedResult(SafeFileHandle handle, IntPtr overlapped, out uint bytes, bool wait);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        static int sequence;
        static byte[] Read(SafeFileHandle handle, int length, int timeout)
        {
            if (length < 1 || length > 4096) return null;
            IntPtr data = Marshal.AllocHGlobal(length), pending = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Overlapped)));
            IntPtr signal = CreateEvent(IntPtr.Zero, true, false, IntPtr.Zero);
            if (signal == IntPtr.Zero) { Marshal.FreeHGlobal(data); Marshal.FreeHGlobal(pending); return null; }
            bool started = false;
            try
            {
                Marshal.StructureToPtr(new Overlapped { Event = signal }, pending, false);
                uint bytes; bool ready = ReadFile(handle, data, (uint)length, out bytes, pending);
                if (!ready)
                {
                    if (Marshal.GetLastWin32Error() != 997) return null;
                    started = true;
                    if (WaitForSingleObject(signal, (uint)Math.Max(1, timeout)) != 0)
                    {
                        NativeHid.CancelIoEx(handle, pending); GetOverlappedResult(handle, pending, out bytes, true); started = false; return null;
                    }
                    ready = GetOverlappedResult(handle, pending, out bytes, false); started = false;
                }
                if (!ready || bytes != length) return null;
                byte[] report = new byte[length]; Marshal.Copy(data, report, 0, length); return report;
            }
            finally
            {
                if (started) { uint ignored; NativeHid.CancelIoEx(handle, pending); GetOverlappedResult(handle, pending, out ignored, true); }
                CloseHandle(signal); Marshal.FreeHGlobal(pending); Marshal.FreeHGlobal(data);
            }
        }
        static WindowsDevice Record(HidInfo info, string source, BatteryReading reading)
        {
            return new WindowsDevice { Key = info.Key, Name = String.IsNullOrWhiteSpace(info.ProductName) || info.ProductName.IndexOf("receiver", StringComparison.OrdinalIgnoreCase) >= 0 ? "Mouse sem fio · " + source : DeviceStyle.CleanName(info.ProductName, "Dispositivo sem fio"), Transport = "Receptor USB · 2,4 GHz", Source = source, IconKey = "mouse", Level = reading == null ? null : reading.Level, Charge = reading == null ? ChargeState.Unknown : reading.Charge, Connected = reading != null, ObservedAt = DateTime.UtcNow, Priority = 3 };
        }
        static byte[] AresonQuery(SafeFileHandle command, SafeFileHandle input, byte code)
        {
            byte[] request = new byte[17]; request[0] = 8; request[1] = code; request[16] = (byte)(0x55 - 8 - code);
            NativeHid.HidD_FlushQueue(input);
            if (!NativeHid.HidD_SetFeature(command, request, request.Length)) return null;
            Stopwatch elapsed = Stopwatch.StartNew();
            while (elapsed.ElapsedMilliseconds < 1200)
            {
                byte[] report = Read(input, 17, (int)(1200 - elapsed.ElapsedMilliseconds));
                if (report == null) break;
                if (BatteryProtocols.AresonFrame(report, code, code == 3 ? 1 : 2)) return report;
            }
            return null;
        }
        static BatteryReading Areson(HidInfo commandInfo, IEnumerable<HidInfo> all)
        {
            HidInfo response = all.FirstOrDefault(i => i.Key == commandInfo.Key && i.Vendor == commandInfo.Vendor && i.Product == commandInfo.Product && i.InterfaceNumber == 1 && i.Page == 0xFF01 && i.Usage == 0 && i.InputLength == 17);
            if (response == null) return null;
            using (SafeFileHandle command = NativeHid.CreateFile(commandInfo.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            using (SafeFileHandle input = NativeHid.CreateFile(response.Path, 0x80000000u, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
            {
                if (command.IsInvalid || input.IsInvalid) return null;
                byte[] link = AresonQuery(command, input, 3);
                if (link == null || link[6] != 1) return null;
                return BatteryProtocols.Areson(AresonQuery(command, input, 4));
            }
        }
        static byte[] SinowealthQuery(SafeFileHandle handle, byte command)
        {
            byte[] request = new byte[8]; request[0] = 5; request[1] = command;
            if (!NativeHid.HidD_SetFeature(handle, request, 8)) return null;
            Thread.Sleep(100);
            byte[] response = new byte[8]; response[0] = 5;
            return NativeHid.HidD_GetFeature(handle, response, 8) ? response : null;
        }
        static BatteryReading Sinowealth(HidInfo info)
        {
            using (SafeFileHandle handle = NativeHid.CreateFile(info.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (handle.IsInvalid) return null;
                byte[] link = SinowealthQuery(handle, 0x80);
                if (link == null || link[0] != 5 || link[1] != 0x80 || link[2] != 1) return null;
                return BatteryProtocols.Sinowealth(link, SinowealthQuery(handle, 0x90));
            }
        }
        static BatteryReading Evision(HidInfo info)
        {
            using (SafeFileHandle command = NativeHid.CreateFile(info.Path, 0x40000000u, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            using (SafeFileHandle input = NativeHid.CreateFile(info.Path, 0x80000000u, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
            {
                if (command.IsInvalid || input.IsInvalid) return null;
                ushort token = (ushort)(Interlocked.Increment(ref sequence) % 65535 + 1);
                byte[] request = new byte[32]; request[0] = 4; request[1] = (byte)token; request[2] = (byte)(token >> 8); request[3] = 0x1A; request[4] = 2;
                NativeHid.HidD_FlushQueue(input); uint written;
                if (!WriteFile(command, request, (uint)request.Length, out written, IntPtr.Zero) || written != request.Length) return null;
                Stopwatch elapsed = Stopwatch.StartNew();
                while (elapsed.ElapsedMilliseconds < 1000)
                {
                    byte[] reply = Read(input, 32, (int)(1000 - elapsed.ElapsedMilliseconds)); if (reply == null) return null;
                    BatteryReading battery = BatteryProtocols.Evision(reply, token); if (battery != null) return battery;
                }
                return null;
            }
        }
        static byte[] CompxQuery(SafeFileHandle command, SafeFileHandle input, byte code)
        {
            byte[] request = new byte[17]; request[0] = 8; request[1] = code; request[16] = (byte)(0x55 - 8 - code);
            NativeHid.HidD_FlushQueue(input); uint written;
            if (!WriteFile(command, request, (uint)request.Length, out written, IntPtr.Zero) || written != request.Length) return null;
            Stopwatch elapsed = Stopwatch.StartNew();
            while (elapsed.ElapsedMilliseconds < 1000)
            {
                byte[] reply = Read(input, 17, (int)(1000 - elapsed.ElapsedMilliseconds));
                if (reply == null) return null;
                if (BatteryProtocols.CompxFrame(reply, code)) return reply;
            }
            return null;
        }
        static BatteryReading Compx(HidInfo info)
        {
            using (SafeFileHandle command = NativeHid.CreateFile(info.Path, 0x40000000u, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            using (SafeFileHandle input = NativeHid.CreateFile(info.Path, 0x80000000u, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
            {
                if (command.IsInvalid || input.IsInvalid) return null;
                byte[] link = CompxQuery(command, input, 3);
                if (link == null || link[6] != 1) return null;
                return BatteryProtocols.Compx(CompxQuery(command, input, 4));
            }
        }
        static BatteryReading Standard(HidInfo info)
        {
            if (info.FeatureLength < 1 || info.FeatureLength > 4096) return null;
            using (SafeFileHandle handle = NativeHid.CreateFile(info.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (handle.IsInvalid) return null;
                IntPtr preparsed;
                if (!NativeHid.HidD_GetPreparsedData(handle, out preparsed)) return null;
                try
                {
                    foreach (BatteryField field in info.BatteryFields)
                    {
                        byte[] report = new byte[info.FeatureLength]; report[0] = field.Report;
                        if (!NativeHid.HidD_GetFeature(handle, report, report.Length)) continue;
                        uint raw;
                        if (NativeHid.HidP_GetUsageValue(2, 6, field.Link, 0x20, out raw, preparsed, report, (uint)report.Length) != 0x110000) continue;
                        int? level = BatteryProtocols.HidPercent(raw, field.Minimum, field.Maximum);
                        if (level.HasValue) return new BatteryReading { Level = level, Charge = ChargeState.Unknown };
                    }
                }
                finally { NativeHid.HidD_FreePreparsedData(preparsed); }
            }
            return null;
        }
        public static List<WindowsDevice> ReadAll()
        {
            List<HidInfo> all = NativeHid.Enumerate(true);
            List<WindowsDevice> records = new List<WindowsDevice>();
            foreach (HidInfo info in all)
            {
                if (all.Any(known => known.Key == info.Key && (known.IsHeadset || known.IsMouse)) || records.Any(r => r.Key == info.Key && r.Level.HasValue)) continue;
                string profile = BatteryProtocols.Profile(info);
                try
                {
                    BatteryReading reading = profile == "Redragon / Areson" ? Areson(info, all) : profile == "Redragon / Sinowealth" ? Sinowealth(info) : profile == "Redragon / Evision" ? Evision(info) : profile == "Redragon / Compx" ? Compx(info) : info.BatteryFields.Count > 0 ? Standard(info) : null;
                    if (profile == null && reading == null) continue;
                    WindowsDevice record = Record(info, profile ?? "HID · bateria padrão", reading);
                    if (profile == null) { record.IconKey = DeviceDiscovery.IconFor(info.ProductName); record.Transport = "HID · bateria padrão"; record.Name = DeviceStyle.CleanName(info.ProductName, "Dispositivo com bateria"); }
                    records.Add(record);
                }
                catch (Exception) { /* Access denied or an absent response never produces a percentage. */ }
            }
            return records;
        }
    }
}
