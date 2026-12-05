using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace BateriaHub
{
    internal sealed class CompatibilityRow
    {
        public string Dispositivo { get; set; }
        public string Fabricante { get; set; }
        public string USB { get; set; }
        public string Leitor { get; set; }
        public string Situacao { get; set; }
        public string Interfaces { get; set; }
    }
    internal static class CompatibilityReport
    {
        public static CompatibilityRow Describe(IEnumerable<HidInfo> interfaces)
        {
            HidInfo[] items = interfaces.ToArray(); HidInfo first = items[0];
            string profile = items.Select(BatteryProtocols.Profile).FirstOrDefault(p => p != null);
            string reader = items.Any(i => i.IsHeadset) ? "Logitech G321" : items.Any(i => i.IsMouse) ? "DELUX Xenta" : profile ?? (items.Any(i => i.BatteryFields.Count > 0) ? "HID Battery Strength" : "Não identificado");
            string name = items.Select(i => i.ProductName).FirstOrDefault(n => !String.IsNullOrWhiteSpace(n)) ?? "Periférico HID";
            return new CompatibilityRow { Dispositivo = DeviceStyle.CleanName(name, "Periférico HID"), Fabricante = DeviceStyle.CleanName(items.Select(i => i.Manufacturer).FirstOrDefault(n => !String.IsNullOrWhiteSpace(n)), "Não informado"), USB = first.Vendor.ToString("X4") + ":" + first.Product.ToString("X4"), Leitor = reader, Situacao = reader == "Não identificado" ? "Sem leitor de bateria confirmado. Pode ser com fio; não ocupa a bandeja." : "Leitor implementado. A leitura precisa de resposta válida do aparelho.", Interfaces = String.Join("; ", items.Select(i => String.Format("MI_{0} {1:X4}:{2:X4} entrada={3} saída={4} feature={5}", i.InterfaceNumber, i.Page, i.Usage, i.InputLength, i.OutputLength, i.FeatureLength))) };
        }
        public static List<CompatibilityRow> Read()
        {
            List<CompatibilityRow> rows = NativeHid.Enumerate(true).GroupBy(i => i.Key + ":" + i.Vendor + ":" + i.Product).Select(Describe).ToList();
            foreach (DeviceInterfaceInfo item in DeviceInterfaces.Read(new Guid("781aee18-7733-4ce4-add0-91f41c67b592")))
                rows.Add(new CompatibilityRow { Dispositivo = item.Name, USB = "Bluetooth LE", Leitor = "Battery Service 180F / 2A19", Situacao = "O leitor procura o serviço padrão. Nem todo aparelho o disponibiliza.", Interfaces = "Interface Bluetooth LE do Windows" });
            return rows.OrderByDescending(r => r.Dispositivo.IndexOf("redragon", StringComparison.OrdinalIgnoreCase) >= 0 || r.Leitor.StartsWith("Redragon")).ThenBy(r => r.Dispositivo).ToList();
        }
        public static string Json(IEnumerable<CompatibilityRow> rows)
        {
            return new JavaScriptSerializer().Serialize(new { app = "BateriaHub", version = typeof(Program).Assembly.GetName().Version.ToString(), checkedAtUtc = DateTime.UtcNow.ToString("o"), readers = new[] { "Windows", "Bluetooth Battery Service", "HID Battery Strength (Feature)", "Redragon / Areson 25A7:FA07/FA08", "Redragon / Sinowealth 258A:002F", "Redragon / Evision 320F:226F", "Redragon / Compx 3554:F55D/F5D5" }, note = "Diagnóstico local: IDs de modelo e capacidades, sem números de série, endereços Bluetooth, caminhos de dispositivo ou envio automático.", devices = rows.ToArray() });
        }
        public static void Save(string path, IEnumerable<CompatibilityRow> rows) { File.WriteAllText(path, Json(rows), new System.Text.UTF8Encoding(false)); }
    }
    internal sealed class CompatibilityForm : Form
    {
        readonly DataGridView table;
        readonly Label state;
        readonly Button scan, export;
        List<CompatibilityRow> rows = new List<CompatibilityRow>();
        public CompatibilityForm()
        {
            Text = "BateriaHub · Compatibilidade e diagnóstico"; BackColor = Theme.Background; ForeColor = Theme.Ink; Font = new Font("Segoe UI", 10);
            ClientSize = new Size(960, 540); MinimumSize = new Size(780, 460); StartPosition = FormStartPosition.CenterScreen; Icon = Theme.Icon(Theme.Mint, null, false);
            HandleCreated += (s, e) => Theme.DarkTitle(this);
            Label hint = new Label { Text = "Conecte os receptores e ligue os aparelhos. A lista abaixo é um diagnóstico; não cria ícones na bandeja.", AutoSize = false, ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 53, Padding = new Padding(16, 16, 8, 0) };
            table = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, BackgroundColor = Theme.Surface, BorderStyle = BorderStyle.None, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, EnableHeadersVisualStyles = false };
            table.DefaultCellStyle.BackColor = Theme.Surface; table.DefaultCellStyle.ForeColor = Theme.Ink; table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.ColumnHeadersDefaultCellStyle.BackColor = Theme.Background; table.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Mint;
            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 94 };
            state = new Label { Text = "Procurando interfaces…", ForeColor = Theme.Muted, AutoSize = false }; state.SetBounds(16, 9, 890, 27); footer.Controls.Add(state);
            scan = Theme.Button("Verificar novamente", false, (s, e) => LoadRows()); scan.SetBounds(16, 44, 198, 35);
            export = Theme.Button("Exportar diagnóstico…", true, (s, e) => Export()); export.SetBounds(228, 44, 226, 35); export.Enabled = false;
            footer.Controls.AddRange(new Control[] { scan, export }); Controls.Add(table); Controls.Add(footer); Controls.Add(hint);
            Shown += (s, e) => LoadRows();
        }
        void LoadRows()
        {
            scan.Enabled = export.Enabled = false; state.Text = "Verificando modelos e leitores de bateria…";
            Thread worker = new Thread(delegate()
            {
                List<CompatibilityRow> found = null;
                try { found = CompatibilityReport.Read(); } catch (Exception) { }
                try
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed) return;
                        rows = found ?? new List<CompatibilityRow>(); table.DataSource = rows;
                        state.Text = found == null ? "Não foi possível consultar os dispositivos. Feche outros programas de configuração e tente novamente." : rows.Count + " aparelhos/interfaces agrupados. Leitor implementado não significa validação neste modelo.";
                        scan.Enabled = true; export.Enabled = found != null;
                    }));
                }
                catch (InvalidOperationException) { }
            });
            worker.IsBackground = true; worker.Name = "Compatibility diagnostic"; worker.Start();
        }
        void Export()
        {
            using (SaveFileDialog dialog = new SaveFileDialog { Filter = "Diagnóstico JSON|*.json", FileName = "BateriaHub-compatibilidade.json" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { CompatibilityReport.Save(dialog.FileName, rows); state.Text = "Diagnóstico salvo. O app não envia esse arquivo automaticamente."; }
                catch (Exception ex) { MessageBox.Show(this, "Não foi possível salvar: " + ex.Message, Program.Title); }
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) Icon.Dispose(); base.Dispose(disposing); }
    }
}
