using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace BateriaHub
{
    internal enum ChargeState { Unknown, OnBattery, Charging, Full }
    internal static class Protocol
    {
        public static int? Headset(byte[] report)
        {
            if (report == null || report.Length < 15 || report[0] != 0x27 || report[1] != 0x2B || report[2] != 0 || report[3] != 0x0B || report[14] > 100) return null;
            return report[14];
        }
        public static MouseFrame Mouse(byte[] report)
        {
            if (report == null || report.Length < 5 || report[0] != 3 || (report[1] != 0x30 && report[1] != 0x50) || (report[2] != 0x40 && report[2] != 0x41)) return null;
            if (report[3] == 2) return new MouseFrame { Charge = ChargeState.Full, Level = 100, Model = report[1] };
            if (report[3] == 3) return new MouseFrame { Charge = ChargeState.Charging, Model = report[1] };
            if (report[3] != 1 || report[4] == 0 || report[4] > 100) return null;
            return new MouseFrame { Level = report[4], Charge = ChargeState.OnBattery, Model = report[1] };
        }
    }
    internal sealed class MouseFrame
    {
        public int? Level; public ChargeState Charge; public int Model;
        public bool Power { get { return Charge == ChargeState.Charging || Charge == ChargeState.Full; } }
        public bool Same(MouseFrame other) { return other != null && Level == other.Level && Charge == other.Charge && Model == other.Model; }
    }
    internal sealed class HeadsetChargeTracker
    {
        int? previous;
        int rises;
        DateTime previousAt, lastRise;
        public bool Observe(int level, DateTime now)
        {
            if (!previous.HasValue || (now - previousAt).TotalSeconds > 100) rises = 0;
            else if (level < previous.Value || level - previous.Value > 5) rises = 0;
            else if (level > previous.Value)
            {
                if ((now - lastRise).TotalMinutes > 5) rises = 0;
                rises++; lastRise = now;
            }
            previous = level; previousAt = now;
            return IsCharging(now);
        }
        public bool IsCharging(DateTime now) { return rises >= 2 && (now - lastRise).TotalMinutes < 5; }
    }
    internal sealed class MouseTracker
    {
        MouseFrame candidate;
        DateTime at;
        public MouseFrame Observe(MouseFrame frame, DateTime now)
        {
            bool confirmed = (now - at).TotalSeconds < 15 && frame.Same(candidate);
            candidate = frame; at = now;
            return confirmed ? frame : null;
        }
        public void Reset() { candidate = null; at = DateTime.MinValue; }
    }
    internal sealed class HistoryPoint { public DateTime At; public int Level; }
    internal sealed class DeviceView
    {
        public string Id, Name, Detail, Status, Error;
        public string ModelName, Transport, Source, IconKey;
        public DeviceStyle Style;
        public bool Receiver, Online, ExternalPower;
        public ChargeState Charge;
        public bool ChargingEstimated;
        public int? Level, LastLevel;
        public DateTime LastSeen, LastLevelAt;
        public List<HistoryPoint> History;
    }
    internal sealed class DeviceData
    {
        public readonly string Id, Name;
        public bool SystemDevice, ConnectionConfirmed;
        public string Transport = "Receptor USB", Source = "USB HID", IconKey = "battery";
        public bool Receiver, ExternalPower;
        public ChargeState Charge;
        public bool ChargingEstimated;
        readonly HeadsetChargeTracker chargeTracker = new HeadsetChargeTracker();
        public int? Level, LastLevel;
        public DateTime LastSeen, LastLevelAt;
        public string Error = "";
        public List<HistoryPoint> History = new List<HistoryPoint>();
        public DeviceData(string id, string name) { Id = id; Name = name; }
        public void ApplyWindows(WindowsDevice record)
        {
            SystemDevice = true; Receiver = true; ConnectionConfirmed = record.Connected == true;
            Transport = record.Transport; Source = record.Source; IconKey = record.IconKey;
            if (ConnectionConfirmed)
            {
                DateTime observed = record.ObservedAt == DateTime.MinValue ? DateTime.UtcNow : record.ObservedAt;
                if (record.ObservedAt == DateTime.MinValue || observed > LastSeen)
                {
                    int priorCount = History.Count;
                    Receive(record.Level, record.Charge, false); LastSeen = observed;
                    if (record.Level.HasValue) { LastLevelAt = observed; if (History.Count > priorCount) History[History.Count - 1].At = observed; }
                }
            }
            else { Level = null; Charge = ChargeState.Unknown; }
        }
        public void Receive(int? level, bool power)
        {
            Receive(level, power ? ChargeState.Charging : ChargeState.OnBattery, false);
        }
        public void Receive(int? level, ChargeState charge, bool estimated)
        {
            LastSeen = DateTime.UtcNow; Error = ""; Level = level;
            if (Id == "g321" && level.HasValue)
            {
                bool trend = chargeTracker.Observe(level.Value, LastSeen);
                charge = level == 100 ? ChargeState.Full : trend ? ChargeState.Charging : ChargeState.Unknown;
                estimated = trend && level < 100;
            }
            Charge = charge; ChargingEstimated = estimated;
            ExternalPower = charge == ChargeState.Charging || (Id == "m900" && charge == ChargeState.Full);
            if (!level.HasValue) return;
            LastLevel = level; LastLevelAt = LastSeen;
            if (History.Count == 0 || History[History.Count - 1].Level != level.Value || (LastSeen - History[History.Count - 1].At).TotalMinutes >= 1)
                History.Add(new HistoryPoint { At = LastSeen, Level = level.Value });
            History.RemoveAll(p => (LastSeen - p.At).TotalHours > 24);
        }
        public DeviceView View()
        {
            if (SystemDevice) return SystemView();
            bool online = Receiver && (DateTime.UtcNow - LastSeen).TotalSeconds < (Id == "g321" ? 75 : 15);
            ChargeState state = online ? Charge : ChargeState.Unknown;
            bool inferred = online && ChargingEstimated && chargeTracker.IsCharging(DateTime.UtcNow);
            if (ChargingEstimated && !inferred) state = ChargeState.Unknown;
            if (online && Level == 100) state = ChargeState.Full;
            string status = !online ? (Receiver ? "Em repouso ou desligado" : "Receptor desconectado") : state == ChargeState.Full ? "Carga completa" : state == ChargeState.Charging ? (inferred ? "Carregando · estimado" : "Carregando") : "Conectado";
            string detail;
            if (online && state == ChargeState.Full) detail = "Bateria em 100%. O aviso de carga completa funciona mesmo com o painel fechado.";
            else if (online && Id == "m900" && state == ChargeState.Charging) detail = "Carregamento informado pelo mouse. A porcentagem fica congelada durante a carga; o estado de carga completa é recebido separadamente.";
            else if (online && inferred) detail = "Carregamento estimado após duas subidas da bateria. O fone não informa o cabo conectado; a estimativa pode demorar a mudar ao desconectar.";
            else if (online && Id == "g321") detail = "O fone informa a porcentagem, mas não o estado do cabo. A carga será estimada após duas subidas consecutivas da bateria.";
            else if (online) detail = "Bateria informada pelo mouse e confirmada em duas leituras.";
            else if (Error.Length > 0) detail = Error;
            else if (Receiver) detail = Id == "g321" ? "Ligue o fone e use a conexão LIGHTSPEED para receber a leitura." : "Mova ou clique no mouse. Ele pode estar em repouso, desligado ou no Bluetooth.";
            else detail = "Conecte o receptor USB deste dispositivo ao computador.";
            return new DeviceView { Id = Id, Name = Name, Transport = Transport, Source = Source, IconKey = Id == "g321" ? "headset" : "mouse", Receiver = Receiver, Online = online, ExternalPower = online && (state == ChargeState.Charging || (Id == "m900" && Charge == ChargeState.Full)), Charge = state, ChargingEstimated = inferred, Level = online ? Level : null, LastLevel = LastLevel, LastSeen = LastSeen, LastLevelAt = LastLevelAt, Status = status, Detail = detail, Error = Error, History = new List<HistoryPoint>(History) };
        }
        DeviceView SystemView()
        {
            bool online = Receiver && ConnectionConfirmed && (DateTime.UtcNow - LastSeen).TotalSeconds < 75;
            int? level = online ? Level : null;
            ChargeState state = !online ? ChargeState.Unknown : level == 100 ? ChargeState.Full : Charge;
            string status = !Receiver ? "Desconectado" : !ConnectionConfirmed ? "Conexão não confirmada" : !online ? "Aguardando atualização" : !level.HasValue ? "Bateria não informada" : state == ChargeState.Charging ? "Carregando" : state == ChargeState.Full ? "Carga completa" : "Conectado";
            string detail = !online ? "A leitura anterior não é apresentada como bateria atual. Conecte ou acorde o dispositivo e atualize." : !level.HasValue ? "Dispositivo detectado sem porcentagem disponível. Abra Compatibilidade e diagnóstico para conferir os leitores." : "Leitura: " + Source + ". Alguns receptores e drivers podem manter valores em cache; o carregamento só aparece quando informado pelo dispositivo.";
            return new DeviceView { Id = Id, Name = Name, Transport = Transport, Source = Source, IconKey = IconKey, Receiver = Receiver, Online = online, Level = level, LastLevel = LastLevel, LastSeen = LastSeen, LastLevelAt = LastLevelAt, Charge = state, ExternalPower = online && Charge == ChargeState.Charging, Status = status, Detail = detail, Error = Error, History = new List<HistoryPoint>(History) };
        }
    }
    internal sealed class BatteryMonitor : IDisposable
    {
        readonly object gate = new object();
        readonly DeviceData headset = new DeviceData("g321", "Logitech G321");
        readonly DeviceData mouse = new DeviceData("m900", "DELUX M900 Pro");
        readonly Dictionary<string, DeviceData> discovered = new Dictionary<string, DeviceData>();
        Dictionary<string, List<HistoryPoint>> savedHistory = new Dictionary<string, List<HistoryPoint>>();
        readonly WindowsDeviceSource windows = new WindowsDeviceSource();
        readonly PollingDeviceSource hid = new PollingDeviceSource("Bateria HID / Redragon", HidBatteryReader.ReadAll);
        readonly PollingDeviceSource bluetooth = new PollingDeviceSource("Bateria Bluetooth LE", BluetoothBatteryReader.ReadAll);
        int windowsRevision, hidRevision, bluetoothRevision;
        bool windowsHeadset, windowsMouse;
        public string DiscoveryError = "";
        readonly Dictionary<string, HidConnection> connections = new Dictionary<string, HidConnection>();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly string dataPath;
        readonly bool persist;
        volatile bool stopped;
        volatile bool refresh;
        readonly MouseTracker mouseTracker = new MouseTracker();
        readonly Thread worker;
        public string ScanError = "";
        public List<string> Interfaces = new List<string>();
        public BatteryMonitor(string folder, bool persistHistory = true)
        {
            persist = persistHistory; dataPath = Path.Combine(folder, "history.json"); Load();
            worker = new Thread(Work); worker.IsBackground = true; worker.Name = "Battery monitor"; worker.Start();
        }
        void Load()
        {
            try
            {
                if (!File.Exists(dataPath)) return;
                Dictionary<string, List<HistoryPoint>> saved = new JavaScriptSerializer().Deserialize<Dictionary<string, List<HistoryPoint>>>(File.ReadAllText(dataPath));
                if (saved == null) return;
                savedHistory = saved;
                foreach (DeviceData d in new[] { headset, mouse })
                {
                    List<HistoryPoint> points;
                    if (!saved.TryGetValue(d.Id, out points) || points == null) continue;
                    d.History = points.Where(p => p != null && p.Level >= 0 && p.Level <= 100 && p.At <= DateTime.UtcNow && (DateTime.UtcNow - p.At).TotalHours <= 24).OrderBy(p => p.At).ToList();
                    if (d.History.Count > 0) { HistoryPoint last = d.History[d.History.Count - 1]; d.LastLevel = last.Level; d.LastLevelAt = last.At; }
                }
            }
            catch (Exception) { /* An invalid history never blocks live monitoring. */ }
        }
        void Save()
        {
            if (!persist) return;
            try
            {
                string json;
                lock (gate)
                {
                    Dictionary<string, List<HistoryPoint>> history = new Dictionary<string, List<HistoryPoint>>(savedHistory);
                    foreach (DeviceData device in discovered.Values.Concat(new[] { headset, mouse })) history[device.Id] = device.History;
                    json = new JavaScriptSerializer().Serialize(history);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(dataPath));
                string temporary = dataPath + ".tmp";
                File.WriteAllText(temporary, json);
                if (File.Exists(dataPath)) File.Replace(temporary, dataPath, null); else File.Move(temporary, dataPath);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        public DeviceView[] Snapshot()
        {
            lock (gate) return new[] { headset, mouse }.Where(d => d.Receiver || d.LastLevel.HasValue).Concat(discovered.Values.OrderBy(d => d.Name).ThenBy(d => d.Id)).Select(d => d.View()).ToArray();
        }
        public void Refresh() { refresh = true; wake.Set(); windows.Refresh(); hid.Refresh(); bluetooth.Refresh(); }
        void UpdateWindows()
        {
            int revision, nextHid, nextBluetooth; string error, hidError, bluetoothError;
            WindowsDevice[] system = windows.Snapshot(out revision, out error);
            WindowsDevice[] hidDevices = hid.Snapshot(out nextHid, out hidError);
            WindowsDevice[] bluetoothDevices = bluetooth.Snapshot(out nextBluetooth, out bluetoothError);
            if (revision == windowsRevision && nextHid == hidRevision && nextBluetooth == bluetoothRevision) return;
            WindowsDevice[] found = BatteryProtocols.Merge(system.Concat(hidDevices).Concat(bluetoothDevices), DateTime.UtcNow);
            lock (gate)
            {
                windowsRevision = revision; hidRevision = nextHid; bluetoothRevision = nextBluetooth;
                DiscoveryError = String.Join(" ", new[] { error, hidError, bluetoothError }.Where(e => !String.IsNullOrEmpty(e)));
                windowsHeadset = found.Any(d => d.KnownId == "g321"); windowsMouse = found.Any(d => d.KnownId == "m900");
                headset.Receiver |= windowsHeadset; mouse.Receiver |= windowsMouse;
                foreach (DeviceData previous in discovered.Values) previous.Receiver = false;
                foreach (WindowsDevice record in found)
                {
                    if (record.KnownId != null) continue;
                    string id = DeviceDiscovery.StableId(record.Key);
                    DeviceData device;
                    if (!discovered.TryGetValue(id, out device))
                    {
                        device = new DeviceData(id, record.Name ?? "Dispositivo") { SystemDevice = true };
                        List<HistoryPoint> history;
                        if (savedHistory.TryGetValue(id, out history) && history != null)
                        {
                            device.History = history.Where(p => p != null && p.Level >= 0 && p.Level <= 100 && p.At <= DateTime.UtcNow && (DateTime.UtcNow - p.At).TotalHours <= 24).OrderBy(p => p.At).ToList();
                            if (device.History.Count > 0) { HistoryPoint last = device.History.Last(); device.LastLevel = last.Level; device.LastLevelAt = last.At; }
                        }
                        discovered.Add(id, device);
                    }
                    device.ApplyWindows(record);
                }
            }
        }
        void Receive(HidInfo info, byte[] buffer)
        {
            lock (gate)
            {
                if (info.IsHeadset)
                {
                    int? level = Protocol.Headset(buffer);
                    if (level.HasValue) headset.Receive(level, false);
                }
                else
                {
                    MouseFrame frame = Protocol.Mouse(buffer);
                    if (frame == null) return;
                    MouseFrame confirmed = mouseTracker.Observe(frame, DateTime.UtcNow);
                    if (confirmed != null) mouse.Receive(confirmed.Level, confirmed.Charge, false);
                }
            }
        }
        void Scan()
        {
            List<HidInfo> all = NativeHid.Enumerate();
            List<HidInfo> selected = all.Where(i => i.IsHeadset || i.IsMouse).ToList();
            // Prefer the dedicated status collection. Only use FF00:0001 if it is absent.
            if (selected.Any(i => i.IsMouse && i.Page == 0x000A)) selected.RemoveAll(i => i.IsMouse && i.Page != 0x000A);
            lock (gate)
            {
                headset.Receiver = windowsHeadset || all.Any(i => i.Vendor == 0x046D && i.Product == 0x0B39);
                mouse.Receiver = windowsMouse || all.Any(i => i.Vendor == 0x1D57 && (i.Product == 0xFA65 || i.Product == 0xFA60));
                Interfaces = all.Select(i => String.Format("{0:X4}:{1:X4} page={2:X4} usage={3:X4} input={4} feature={5}", i.Vendor, i.Product, i.Page, i.Usage, i.InputLength, i.FeatureLength)).ToList();
                ScanError = "";
            }
            foreach (string path in connections.Keys.ToArray())
            {
                if (!connections[path].Running || !selected.Any(i => i.Path == path))
                {
                    bool wasMouse = connections[path].Info.IsMouse;
                    connections[path].Dispose(); connections.Remove(path);
                    lock (gate)
                    {
                        if (wasMouse) { mouse.LastSeen = DateTime.MinValue; mouseTracker.Reset(); }
                        else headset.LastSeen = DateTime.MinValue;
                    }
                }
            }
            foreach (HidInfo item in selected)
            {
                if (connections.ContainsKey(item.Path)) continue;
                HidInfo info = item;
                try
                {
                    HidConnection connection = new HidConnection(info, bytes => Receive(info, bytes), message => { lock (gate) { (info.IsHeadset ? headset : mouse).Error = message; } });
                    connections.Add(info.Path, connection);
                    if (info.IsHeadset && !connection.QueryHeadset()) lock (gate) headset.Error = "Não foi possível consultar o fone. Tentando novamente automaticamente.";
                }
                catch (Exception ex)
                {
                    lock (gate) (info.IsHeadset ? headset : mouse).Error = "Acesso ao receptor indisponível: " + ex.Message;
                }
            }
        }
        void Work()
        {
            DateTime nextScan = DateTime.MinValue, nextQuery = DateTime.MinValue, nextSave = DateTime.UtcNow.AddSeconds(30), lastQuery = DateTime.MinValue;
            try
            {
                while (!stopped)
                {
                    bool requested = refresh; refresh = false;
                    DateTime now = DateTime.UtcNow;
                    UpdateWindows();
                    if (requested || now >= nextScan)
                    {
                        try { Scan(); } catch (Exception ex) { lock (gate) ScanError = ex.Message; }
                        nextScan = now.AddSeconds(10);
                    }
                    if (now >= nextQuery || (requested && (now - lastQuery).TotalSeconds >= 3))
                    {
                        foreach (HidConnection c in connections.Values) if (c.Info.IsHeadset) c.QueryHeadset();
                        lastQuery = now; nextQuery = now.AddSeconds(30);
                    }
                    if (now >= nextSave) { Save(); nextSave = now.AddSeconds(30); }
                    wake.WaitOne(1000);
                }
            }
            finally { foreach (HidConnection c in connections.Values) c.Dispose(); connections.Clear(); Save(); }
        }
        public void Dispose() { stopped = true; wake.Set(); worker.Join(2500); windows.Dispose(); hid.Dispose(); bluetooth.Dispose(); }
    }
}
