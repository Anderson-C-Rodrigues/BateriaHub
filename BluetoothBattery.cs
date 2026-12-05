using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace BateriaHub
{
    internal sealed class DeviceInterfaceInfo { public string Path, Key, Name; }
    internal static class DeviceInterfaces
    {
        public static List<DeviceInterfaceInfo> Read(Guid category)
        {
            List<DeviceInterfaceInfo> result = new List<DeviceInterfaceInfo>();
            IntPtr set = NativeHid.SetupDiGetClassDevs(ref category, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (set == new IntPtr(-1)) return result;
            try
            {
                for (uint index = 0; index < 256; index++)
                {
                    NativeHid.InterfaceData item = new NativeHid.InterfaceData { Size = Marshal.SizeOf(typeof(NativeHid.InterfaceData)) };
                    if (!NativeHid.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref category, index, ref item)) break;
                    uint required;
                    NativeHid.SetupDiGetDeviceInterfaceDetail(set, ref item, IntPtr.Zero, 0, out required, IntPtr.Zero);
                    if (required < 8 || required > 65536) continue;
                    IntPtr detail = Marshal.AllocHGlobal((int)required);
                    try
                    {
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        WindowsPnp.DeviceInfo device = new WindowsPnp.DeviceInfo { Size = Marshal.SizeOf(typeof(WindowsPnp.DeviceInfo)) };
                        if (!NativeHid.DetailWithDevice(set, ref item, detail, required, out required, ref device)) continue;
                        string key = WindowsPnp.ContainerFor(set, ref device);
                        if (key == null) continue;
                        result.Add(new DeviceInterfaceInfo { Path = Marshal.PtrToStringUni(IntPtr.Add(detail, 4)), Key = key, Name = DeviceStyle.CleanName(WindowsPnp.NameFor(set, ref device), "Dispositivo Bluetooth") });
                    }
                    finally { Marshal.FreeHGlobal(detail); }
                }
            }
            finally { NativeHid.SetupDiDestroyDeviceInfoList(set); }
            return result;
        }
    }
    internal static class BluetoothBatteryReader
    {
        [StructLayout(LayoutKind.Explicit, Size = 20)] internal struct Uuid
        {
            [FieldOffset(0)] public byte Short;
            [FieldOffset(4)] public ushort Number;
            [FieldOffset(4)] public Guid Long;
            public bool Is(ushort value) { return Short != 0 ? Number == value : Long == new Guid("0000" + value.ToString("x4") + "-0000-1000-8000-00805f9b34fb"); }
        }
        [StructLayout(LayoutKind.Sequential)] internal struct Service { public Uuid Uuid; public ushort Handle; }
        [StructLayout(LayoutKind.Sequential)] internal struct Characteristic
        {
            public ushort ServiceHandle;
            public Uuid Uuid;
            public ushort AttributeHandle, ValueHandle;
            public byte Broadcast, Readable, Writable, WritableWithoutResponse, Signed, Notifiable, Indicatable, Extended;
        }
        [DllImport("BluetoothApis.dll")] static extern int BluetoothGATTGetServices(SafeFileHandle device, ushort count, IntPtr services, out ushort actual, uint flags);
        [DllImport("BluetoothApis.dll")] static extern int BluetoothGATTGetCharacteristics(SafeFileHandle device, ref Service service, ushort count, IntPtr characteristics, out ushort actual, uint flags);
        [DllImport("BluetoothApis.dll")] static extern int BluetoothGATTGetCharacteristicValue(SafeFileHandle device, ref Characteristic characteristic, uint size, [Out] byte[] value, out ushort required, uint flags);
        public static int? Decode(byte[] value)
        {
            return value != null && value.Length >= 5 && BitConverter.ToUInt32(value, 0) == 1 && value[4] <= 100 ? (int?)value[4] : null;
        }
        static List<int> ReadLevels(SafeFileHandle device)
        {
            List<int> levels = new List<int>(); ushort count;
            BluetoothGATTGetServices(device, 0, IntPtr.Zero, out count, 0);
            if (count == 0 || count > 128) return levels;
            IntPtr services = Marshal.AllocHGlobal(count * Marshal.SizeOf(typeof(Service)));
            try
            {
                ushort available;
                if (BluetoothGATTGetServices(device, count, services, out available, 0) != 0 || available > count) return levels;
                for (int i = 0; i < available; i++)
                {
                    Service service = (Service)Marshal.PtrToStructure(IntPtr.Add(services, i * Marshal.SizeOf(typeof(Service))), typeof(Service));
                    if (!service.Uuid.Is(0x180F)) continue;
                    ushort characteristicCount;
                    BluetoothGATTGetCharacteristics(device, ref service, 0, IntPtr.Zero, out characteristicCount, 0);
                    if (characteristicCount == 0 || characteristicCount > 256) continue;
                    IntPtr characteristics = Marshal.AllocHGlobal(characteristicCount * Marshal.SizeOf(typeof(Characteristic)));
                    try
                    {
                        ushort actual;
                        if (BluetoothGATTGetCharacteristics(device, ref service, characteristicCount, characteristics, out actual, 0) != 0 || actual > characteristicCount) continue;
                        for (int c = 0; c < actual; c++)
                        {
                            Characteristic characteristic = (Characteristic)Marshal.PtrToStructure(IntPtr.Add(characteristics, c * Marshal.SizeOf(typeof(Characteristic))), typeof(Characteristic));
                            if (!characteristic.Uuid.Is(0x2A19) || characteristic.Readable == 0) continue;
                            byte[] value = new byte[8]; ushort required;
                            // Force a real read: the cached pairing value must not look live.
                            if (BluetoothGATTGetCharacteristicValue(device, ref characteristic, (uint)value.Length, value, out required, 4) != 0 || required > value.Length) continue;
                            int? level = Decode(value); if (level.HasValue) levels.Add(level.Value);
                        }
                    }
                    finally { Marshal.FreeHGlobal(characteristics); }
                }
            }
            finally { Marshal.FreeHGlobal(services); }
            return levels;
        }
        public static List<WindowsDevice> ReadAll()
        {
            List<WindowsDevice> result = new List<WindowsDevice>();
            foreach (DeviceInterfaceInfo info in DeviceInterfaces.Read(new Guid("781aee18-7733-4ce4-add0-91f41c67b592")))
            {
                if (result.Any(r => r.Key == info.Key)) continue;
                try
                {
                    using (SafeFileHandle device = NativeHid.CreateFile(info.Path, 0x80000000u, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                    {
                        if (device.IsInvalid) continue;
                        List<int> levels = ReadLevels(device);
                        if (levels.Count == 0) continue;
                        result.Add(new WindowsDevice { Key = info.Key, Name = info.Name, Transport = "Bluetooth LE", Source = "Bluetooth · Battery Service", IconKey = "battery", Level = levels.Min(), Connected = true, Charge = ChargeState.Unknown, ObservedAt = DateTime.UtcNow, Priority = 2 });
                    }
                }
                catch (Exception) { /* Missing service, access or connection is an unsupported reading. */ }
            }
            return result;
        }
    }
}
