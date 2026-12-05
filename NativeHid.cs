using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BateriaHub
{
    internal sealed class HidInfo
    {
        public string Path;
        public string Key, ProductName, Manufacturer;
        public int InterfaceNumber = -1;
        public List<BatteryField> BatteryFields = new List<BatteryField>();
        public ushort Vendor, Product, Page, Usage, InputLength, OutputLength, FeatureLength;
        public bool IsHeadset { get { return Vendor == 0x046D && Product == 0x0B39 && Page == 0xFF00 && Usage == 0x0212 && Path.Contains("mi_03") && InputLength > 14 && FeatureLength >= 3; } }
        public bool IsMouse { get { return Vendor == 0x1D57 && (Product == 0xFA65 || Product == 0xFA60) && InputLength >= 5 && (Page == 0x000A || (Page == 0xFF00 && Usage == 1)); } }
    }

    internal static class NativeHid
    {
        [StructLayout(LayoutKind.Sequential)] internal struct InterfaceData { public int Size; public Guid Guid; public int Flags; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] internal struct Attributes { public int Size; public ushort Vendor, Product, Version; }
        [StructLayout(LayoutKind.Sequential)] internal struct Caps
        {
            public ushort Usage, Page, InputLength, OutputLength, FeatureLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
            public ushort LinkNodes, InputButtons, InputValues, InputIndices, OutputButtons, OutputValues, OutputIndices, FeatureButtons, FeatureValues, FeatureIndices;
        }
        [DllImport("hid.dll")] internal static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] internal static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)] internal static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr device, ref Guid guid, uint index, ref InterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] internal static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, uint size, out uint required, IntPtr device);
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW", CharSet = CharSet.Unicode, SetLastError = true)] internal static extern bool DetailWithDevice(IntPtr set, ref InterfaceData data, IntPtr detail, uint size, out uint required, ref WindowsPnp.DeviceInfo device);
        [DllImport("setupapi.dll")] internal static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] internal static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [DllImport("hid.dll", SetLastError = true)] internal static extern bool HidD_GetAttributes(SafeFileHandle handle, ref Attributes attributes);
        [DllImport("hid.dll")] internal static extern bool HidD_GetPreparsedData(SafeFileHandle handle, out IntPtr data);
        [DllImport("hid.dll")] internal static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] internal static extern int HidP_GetCaps(IntPtr data, out Caps caps);
        [DllImport("hid.dll", SetLastError = true)] internal static extern bool HidD_SetFeature(SafeFileHandle handle, byte[] data, int size);
        [DllImport("hid.dll", SetLastError = true)] internal static extern bool HidD_GetFeature(SafeFileHandle handle, [In, Out] byte[] data, int size);
        [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle handle, [Out] byte[] value, int size);
        [DllImport("hid.dll")] static extern bool HidD_GetManufacturerString(SafeFileHandle handle, [Out] byte[] value, int size);
        [DllImport("hid.dll")] internal static extern int HidP_GetSpecificValueCaps(int type, ushort page, ushort link, ushort usage, IntPtr caps, ref ushort length, IntPtr preparsed);
        [DllImport("hid.dll")] internal static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, IntPtr preparsed, byte[] report, uint length);
        [DllImport("hid.dll")] internal static extern bool HidD_FlushQueue(SafeFileHandle handle);
        [DllImport("kernel32.dll", SetLastError = true)] internal static extern bool ReadFile(SafeFileHandle handle, byte[] buffer, int count, out int read, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)] internal static extern bool CancelIoEx(SafeFileHandle handle, IntPtr overlapped);

        internal static List<HidInfo> Enumerate(bool allDevices = false)
        {
            List<HidInfo> list = new List<HidInfo>();
            Guid guid; HidD_GetHidGuid(out guid);
            IntPtr set = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (set == new IntPtr(-1)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                for (uint i = 0; i < 512; i++)
                {
                    InterfaceData data = new InterfaceData(); data.Size = Marshal.SizeOf(typeof(InterfaceData));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data))
                    {
                        int error = Marshal.GetLastWin32Error();
                        if (error != 259) throw new Win32Exception(error);
                        break;
                    }
                    uint required;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out required, IntPtr.Zero);
                    if (required < 8 || required > 65536) continue;
                    IntPtr detail = Marshal.AllocHGlobal((int)required);
                    try
                    {
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        WindowsPnp.DeviceInfo deviceInfo = new WindowsPnp.DeviceInfo { Size = Marshal.SizeOf(typeof(WindowsPnp.DeviceInfo)) };
                        if (!DetailWithDevice(set, ref data, detail, required, out required, ref deviceInfo)) continue;
                        string path = Marshal.PtrToStringUni(IntPtr.Add(detail, 4)).ToLowerInvariant();
                        if (!allDevices && !path.Contains("vid_046d&pid_0b39") && !path.Contains("vid_1d57&pid_fa65") && !path.Contains("vid_1d57&pid_fa60")) continue;
                        using (SafeFileHandle handle = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                        {
                            if (handle.IsInvalid) continue;
                            Attributes attributes = new Attributes(); attributes.Size = Marshal.SizeOf(typeof(Attributes));
                            if (!HidD_GetAttributes(handle, ref attributes)) continue;
                            IntPtr preparsed;
                            if (!HidD_GetPreparsedData(handle, out preparsed)) continue;
                            try
                            {
                                Caps caps;
                                if (HidP_GetCaps(preparsed, out caps) != 0x110000) continue;
                                byte[] text = new byte[512];
                                string productName = HidD_GetProductString(handle, text, text.Length) ? Encoding.Unicode.GetString(text).TrimEnd('\0') : "";
                                Array.Clear(text, 0, text.Length);
                                string manufacturer = HidD_GetManufacturerString(handle, text, text.Length) ? Encoding.Unicode.GetString(text).TrimEnd('\0') : "";
                                Match iface = Regex.Match(path, "mi_([0-9a-f]{2})");
                                HidInfo item = new HidInfo { Path = path, Key = WindowsPnp.ContainerFor(set, ref deviceInfo) ?? DeviceDiscovery.StableId(path), ProductName = productName, Manufacturer = manufacturer, InterfaceNumber = iface.Success ? Convert.ToInt32(iface.Groups[1].Value, 16) : -1, Vendor = attributes.Vendor, Product = attributes.Product, Page = caps.Page, Usage = caps.Usage, InputLength = caps.InputLength, OutputLength = caps.OutputLength, FeatureLength = caps.FeatureLength };
                                if (allDevices && caps.FeatureValues > 0) item.BatteryFields = BatteryField.Read(preparsed, caps.FeatureValues);
                                list.Add(item);
                            }
                            finally { HidD_FreePreparsedData(preparsed); }
                        }
                    }
                    finally { Marshal.FreeHGlobal(detail); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return list;
        }
    }

    internal sealed class HidConnection : IDisposable
    {
        readonly SafeFileHandle handle;
        readonly SafeFileHandle queryHandle;
        volatile bool stopped;
        public volatile bool Running;
        public readonly HidInfo Info;
        public HidConnection(HidInfo info, Action<byte[]> received, Action<string> error)
        {
            Info = info;
            handle = NativeHid.CreateFile(info.Path, 0x80000000u, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (handle.IsInvalid) { handle.Dispose(); throw new Win32Exception(Marshal.GetLastWin32Error()); }
            if (info.IsHeadset)
            {
                // Separate file objects keep the blocking input read from serializing a feature query.
                queryHandle = NativeHid.CreateFile(info.Path, 0xC0000000u, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (queryHandle.IsInvalid) { int code = Marshal.GetLastWin32Error(); queryHandle.Dispose(); handle.Dispose(); throw new Win32Exception(code); }
            }
            NativeHid.HidD_FlushQueue(handle);
            Running = true;
            Thread thread = new Thread(delegate()
            {
                try
                {
                    while (!stopped)
                    {
                        byte[] buffer = new byte[info.InputLength]; int read;
                        if (!NativeHid.ReadFile(handle, buffer, buffer.Length, out read, IntPtr.Zero))
                        {
                            if (!stopped) error("Leitura USB interrompida (" + Marshal.GetLastWin32Error() + "). Reconectando...");
                            break;
                        }
                        if (read <= 0) break;
                        if (read != buffer.Length) Array.Resize(ref buffer, read);
                        if (!stopped) received(buffer);
                    }
                }
                catch (Exception ex) { if (!stopped) error("USB: " + ex.Message); }
                finally { Running = false; }
            });
            thread.IsBackground = true; thread.Name = info.IsHeadset ? "G321 battery" : "DELUX battery"; thread.Start();
        }
        public bool QueryHeadset()
        {
            if (stopped || !Running || !Info.IsHeadset) return false;
            // Only the documented battery query, on the G321's FF00:0212 collection.
            byte[] request = new byte[Info.FeatureLength]; request[0] = 0x24; request[1] = 0x2B;
            return NativeHid.HidD_SetFeature(queryHandle, request, request.Length);
        }
        public void Dispose()
        {
            if (stopped) return;
            stopped = true;
            NativeHid.CancelIoEx(handle, IntPtr.Zero);
            handle.Dispose();
            if (queryHandle != null) queryHandle.Dispose();
        }
    }
}
