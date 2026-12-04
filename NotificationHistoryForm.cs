using System;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace BateriaHub
{
    internal sealed class NotificationHistoryForm : Form
    {
        readonly TrayApplication owner;
        readonly ListView list;
        public NotificationHistoryForm(TrayApplication owner)
        {
            this.owner = owner; Text = "BateriaHub · Histórico de avisos"; BackColor = Theme.Background; ForeColor = Theme.Ink; Font = new Font("Segoe UI", 10);
            ClientSize = new Size(850, 440); MinimumSize = new Size(760, 420); StartPosition = FormStartPosition.CenterParent; Icon = Theme.Icon(Theme.Mint, null, false);
            HandleCreated += (s, e) => Theme.DarkTitle(this);
            SettingsForm.LabelAt(this, "Os últimos 50 avisos emitidos neste computador.", 20, 17, 700);
            list = new ListView { View = View.Details, FullRowSelect = true, GridLines = false, BackColor = Theme.Surface, ForeColor = Theme.Ink, BorderStyle = BorderStyle.None, Location = new Point(20, 54), Size = new Size(810, 320), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, ShowItemToolTips = true };
            list.Columns.Add("Data e hora", 145); list.Columns.Add("Dispositivo", 165); list.Columns.Add("Aviso", 160); list.Columns.Add("Mensagem", 490); Controls.Add(list);
            foreach (NotificationEntry entry in owner.Settings.RecentAlerts)
            {
                ListViewItem item = new ListViewItem(entry.At.ToLocalTime().ToString("dd/MM HH:mm:ss")); item.SubItems.Add(entry.Device ?? "BateriaHub"); item.SubItems.Add(entry.Title); item.SubItems.Add(entry.Message); item.ToolTipText = entry.Message; list.Items.Add(item);
            }
            Button export = Theme.Button("Exportar CSV", false, (s, e) => Export()); export.SetBounds(20, 391, 155, 35); export.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; Controls.Add(export);
            Button close = Theme.Button("Fechar", true, (s, e) => Close()); close.SetBounds(704, 391, 126, 35); close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; Controls.Add(close);
        }
        public static string CsvCell(string value)
        {
            value = value ?? "";
            string trimmed = value.TrimStart();
            if (trimmed.Length > 0 && "=+-@".IndexOf(trimmed[0]) >= 0) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        void Export()
        {
            using (SaveFileDialog dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "BateriaHub-avisos.csv", AddExtension = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    StringBuilder csv = new StringBuilder("Data;Dispositivo;Aviso;Mensagem\r\n");
                    foreach (NotificationEntry entry in owner.Settings.RecentAlerts) csv.AppendLine(String.Join(";", new[] { entry.At.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), entry.Device, entry.Title, entry.Message }.Select(CsvCell)));
                    System.IO.File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
                }
                catch (Exception ex) { MessageBox.Show(this, "Não foi possível exportar os avisos.\n" + ex.Message, Program.Title); }
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) Icon.Dispose(); base.Dispose(disposing); }
    }
}
