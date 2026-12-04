using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BateriaHub
{
    internal sealed class StylePreview : Control
    {
        public DeviceStyle Style;
        public StylePreview() { DoubleBuffered = true; BackColor = Theme.Background; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); if (Style == null) return; Graphics g = e.Graphics; Theme.Prepare(g);
            Theme.Box(g, new RectangleF(1, 1, Width - 2, Height - 2), Theme.Surface, Theme.Border, 14);
            Color color = Theme.VisibleColor(Style.Color);
            var state = g.Save(); g.TranslateTransform(Width / 2 - 26, 32); g.ScaleTransform(1.5f, 1.5f); Theme.Device(g, Style, 0, 0, color); g.Restore(state);
            Theme.Label(g, DeviceStyle.CleanName(Style.Name, "Seu dispositivo"), 20, Theme.Ink, new RectangleF(18, 109, Width - 36, 29), true);
            Theme.Text(g, "Prévia da personalização", 13, Theme.Muted, 19, 150);
            Theme.Box(g, new RectangleF(20, 185, Width - 40, 6), color, color, 3);
        }
    }
    internal sealed class SettingsForm : Form
    {
        sealed class DeviceChoice { public string Id, Name; public override string ToString() { return Name; } }
        readonly TrayApplication owner;
        readonly Preferences draft;
        readonly DeviceView[] available;
        readonly ComboBox devicePicker, iconPicker;
        readonly TextBox name, hex;
        readonly Label imageNote;
        readonly Button color;
        readonly StylePreview preview;
        readonly CheckBox startup;
        bool loading;
        string selected = "g321";
        static readonly string[] IconLabels = { "Fone", "Mouse", "Teclado", "Controle", "Caixa de som", "Celular", "Bateria", "Estrela" };
        public SettingsForm(TrayApplication owner, string initialDevice = null)
        {
            this.owner = owner; draft = owner.Settings.Copy(); available = owner.AllDevices ?? new DeviceView[0];
            Text = "BateriaHub · Personalizar"; BackColor = Theme.Background; ForeColor = Theme.Ink; Font = new Font("Segoe UI", 10);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 583); AutoScaleMode = AutoScaleMode.None; Icon = Theme.Icon(Theme.Mint, null, false);
            HandleCreated += (s, e) => Theme.DarkTitle(this);
            Panel appearance = Page("Dispositivos"), alerts = Page("Avisos"), placement = Page("Posição e tamanho"), app = Page("Aplicativo");
            Panel[] pages = { appearance, alerts, placement, app }; Button[] navigation = new Button[pages.Length];
            int navigationWidth = (724 - (pages.Length - 1) * 8) / pages.Length;
            for (int i = 0; i < pages.Length; i++)
            {
                int index = i; pages[i].SetBounds(18, 60, 724, 456); pages[i].Visible = i == 0; Controls.Add(pages[i]);
                navigation[i] = Theme.Button(pages[i].Name, false, (s, e) => { for (int n = 0; n < pages.Length; n++) { pages[n].Visible = n == index; navigation[n].BackColor = n == index ? Theme.Surface : Theme.Background; navigation[n].ForeColor = n == index ? Theme.Mint : Theme.Muted; } });
                navigation[i].SetBounds(18 + i * (navigationWidth + 8), 18, navigationWidth, 35); navigation[i].BackColor = i == 0 ? Theme.Surface : Theme.Background; navigation[i].ForeColor = i == 0 ? Theme.Mint : Theme.Muted; Controls.Add(navigation[i]);
            }
            preview = new StylePreview { Location = new Point(22, 51), Size = new Size(258, 218) }; appearance.Controls.Add(preview);
            LabelAt(appearance, "Veja antes de salvar", 22, 22, 250);
            LabelAt(appearance, "Dispositivo", 312, 18, 350);
            devicePicker = Combo(appearance, 312, 43, 371);
            foreach (DeviceView device in available) devicePicker.Items.Add(new DeviceChoice { Id = device.Id, Name = device.ModelName ?? device.Name });
            devicePicker.AccessibleName = "Dispositivo para personalizar";
            LabelAt(appearance, "Nome no app", 312, 83, 350);
            name = Input(appearance, 312, 108, 371); name.MaxLength = 32;
            name.AccessibleName = "Nome do dispositivo";
            LabelAt(appearance, "Cor do dispositivo", 312, 148, 350);
            hex = Input(appearance, 312, 173, 127); hex.MaxLength = 7;
            hex.AccessibleName = "Cor hexadecimal do dispositivo";
            color = Theme.Button("Escolher cor", false, (s, e) => PickColor()); color.SetBounds(451, 170, 232, 34); appearance.Controls.Add(color);
            string[] palette = { "#70E6B8", "#86B9FF", "#B6A0FF", "#FF8FAF", "#FFB66D", "#FFE47A", "#74DFE8", "#FFFFFF" };
            for (int i = 0; i < palette.Length; i++)
            {
                string value = palette[i]; Button swatch = new Button { BackColor = ColorTranslator.FromHtml(value), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, AccessibleName = "Usar cor " + value }; swatch.FlatAppearance.BorderColor = Theme.Border; swatch.SetBounds(312 + i * 46, 218, 33, 26); swatch.Click += (s, e) => { hex.Text = value; }; appearance.Controls.Add(swatch);
            }
            LabelAt(appearance, "Ícone", 312, 262, 350); iconPicker = Combo(appearance, 312, 288, 203); iconPicker.Items.AddRange(IconLabels);
            iconPicker.AccessibleName = "Ícone do dispositivo";
            Button import = Theme.Button("Usar imagem…", false, (s, e) => ImportImage()); import.SetBounds(527, 286, 156, 33); appearance.Controls.Add(import);
            imageNote = LabelAt(appearance, "", 312, 328, 371); imageNote.Font = new Font("Segoe UI", 9);
            CheckBox hidden = Check(appearance, "Ocultar este dispositivo", 22, 280, false);
            hidden.CheckedChanged += (s, e) => { if (!loading) Current.Hidden = hidden.Checked; };
            Button reset = Theme.Button("Restaurar aparência", false, (s, e) => ResetAppearance()); reset.SetBounds(22, 312, 258, 32); appearance.Controls.Add(reset);
            Label hint = LabelAt(appearance, "PNG, JPG ou ICO de até 5 MB. A imagem é copiada para o app e continua disponível se você mover o arquivo original.", 22, 348, 655); hint.Size = new Size(660, 49); hint.Font = new Font("Segoe UI", 9);
            Label contrast = LabelAt(appearance, "Tons muito escuros recebem ajuste de contraste na exibição.", 22, 412, 655); contrast.Font = new Font("Segoe UI", 9);
            name.TextChanged += (s, e) => { if (!loading) { Current.Name = name.Text; UpdatePreview(); } };
            hex.TextChanged += (s, e) => { if (!loading) { if (DeviceStyle.ValidColor(hex.Text)) Current.ColorHex = hex.Text; hex.ForeColor = DeviceStyle.ValidColor(hex.Text) ? Theme.Ink : Theme.Amber; UpdatePreview(); } };
            iconPicker.SelectedIndexChanged += (s, e) => { if (!loading && iconPicker.SelectedIndex >= 0) { Current.IconKey = DeviceStyle.Icons[iconPicker.SelectedIndex]; Current.IconFile = ""; UpdatePreview(); } };
            devicePicker.SelectedIndexChanged += (s, e) => { if (devicePicker.SelectedItem == null) return; selected = ((DeviceChoice)devicePicker.SelectedItem).Id; LoadDevice(); loading = true; hidden.Checked = Current.Hidden; loading = false; };
            BuildAlerts(alerts);
            BuildPlacement(placement);
            CheckBox separate = Check(app, "Um ícone de bandeja para cada dispositivo", 24, 30, draft.SeparateTrayIcons); separate.CheckedChanged += (s, e) => draft.SeparateTrayIcons = separate.Checked;
            LabelAt(app, "Cada ícone usa o nome, a cor e o desenho escolhidos por você.", 45, 62, 625);
            CheckBox motion = Check(app, "Reduzir animações", 24, 105, draft.ReduceMotion); motion.CheckedChanged += (s, e) => draft.ReduceMotion = motion.Checked;
            startup = Check(app, "Iniciar com o Windows, diretamente na bandeja", 24, 157, owner.IsStartupEnabled());
            Button snooze = Theme.Button(owner.Paused ? "Retomar avisos" : "Pausar avisos por 1 hora", false, (s, e) => { owner.ToggleSnooze(); snoozeText(); });
            snooze.SetBounds(24, 217, 301, 38); app.Controls.Add(snooze);
            Action updateSnooze = () => snooze.Text = owner.Paused ? "Retomar avisos" : "Pausar avisos por 1 hora";
            snoozeUpdater = updateSnooze;
            Button log = Theme.Button("Histórico de avisos", false, (s, e) => owner.OpenNotificationHistory(this)); log.SetBounds(342, 217, 301, 38); app.Controls.Add(log);
            LabelAt(app, "As escolhas ficam neste computador. Nenhuma conta ou conexão com a internet é necessária.", 24, 296, 640).Size = new Size(640, 50);
            LabelAt(this, "As alterações de aparência só entram ao salvar.", 20, 540, 430);
            Button cancel = Theme.Button("Cancelar", false, (s, e) => { DialogResult = DialogResult.Cancel; Close(); }); cancel.SetBounds(480, 533, 120, 36);
            Button save = Theme.Button("Salvar", true, (s, e) => Save()); save.SetBounds(614, 533, 128, 36); Controls.AddRange(new Control[] { cancel, save }); AcceptButton = save; CancelButton = cancel;
            if (available.Length > 0) devicePicker.SelectedIndex = Math.Max(0, Array.FindIndex(available, d => d.Id == initialDevice));
            else { appearance.Enabled = false; LabelAt(appearance, "Conecte um aparelho e reabra as configurações.", 22, 18, 670); hex.Text = "#86B9FF"; }
        }
        Action snoozeUpdater;
        void snoozeText() { if (snoozeUpdater != null) snoozeUpdater(); }
        DeviceStyle Current { get { return draft.StyleFor(selected); } }
        static Panel Page(string text) { return new Panel { Name = text, BackColor = Theme.Background, ForeColor = Theme.Ink }; }
        internal static Label LabelAt(Control parent, string text, int x, int y, int width)
        {
            Label label = new Label { Text = text, ForeColor = Theme.Muted, AutoSize = false, Location = new Point(x, y), Size = new Size(width, 25), BackColor = Color.Transparent }; parent.Controls.Add(label); return label;
        }
        static TextBox Input(Control parent, int x, int y, int width)
        {
            TextBox field = new TextBox { BackColor = Theme.Surface, ForeColor = Theme.Ink, BorderStyle = BorderStyle.FixedSingle, Location = new Point(x, y), Size = new Size(width, 29) }; parent.Controls.Add(field); return field;
        }
        static ComboBox Combo(Control parent, int x, int y, int width)
        {
            ComboBox field = new ComboBox { BackColor = Theme.Surface, ForeColor = Theme.Ink, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Location = new Point(x, y), Size = new Size(width, 30) }; parent.Controls.Add(field); return field;
        }
        static CheckBox Check(Control parent, string text, int x, int y, bool value)
        {
            CheckBox check = new CheckBox { Text = text, Checked = value, AutoSize = true, ForeColor = Theme.Ink, Location = new Point(x, y) }; parent.Controls.Add(check); return check;
        }
        void LoadDevice()
        {
            loading = true; DeviceStyle style = Current; name.Text = style.Name; hex.Text = style.ColorHex; iconPicker.SelectedIndex = Array.IndexOf(DeviceStyle.Icons, style.IconKey); loading = false; UpdatePreview();
        }
        void UpdatePreview()
        {
            preview.Style = Current.Copy(); preview.Invalidate(); color.BackColor = Theme.VisibleColor(Current.Color); color.ForeColor = Theme.Background;
            imageNote.Text = String.IsNullOrEmpty(Current.IconFile) ? "Escolha um desenho ou importe sua própria imagem." : "Imagem própria selecionada. Escolha um ícone para removê-la.";
        }
        void PickColor()
        {
            using (ColorDialog dialog = new ColorDialog { Color = Current.Color, FullOpen = true, AnyColor = true }) if (dialog.ShowDialog(this) == DialogResult.OK) hex.Text = "#" + dialog.Color.R.ToString("X2") + dialog.Color.G.ToString("X2") + dialog.Color.B.ToString("X2");
        }
        void ImportImage()
        {
            using (OpenFileDialog dialog = new OpenFileDialog { Filter = "Imagens|*.png;*.jpg;*.jpeg;*.ico", Title = "Escolher ícone do dispositivo" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { Current.IconFile = IconAssets.Import(dialog.FileName); UpdatePreview(); }
                catch (Exception ex) { MessageBox.Show(this, "Não foi possível usar a imagem.\n" + ex.Message, Program.Title); }
            }
        }
        void ResetAppearance()
        {
            DeviceStyle defaults = DeviceStyle.Default(selected), current = Current;
            DeviceView device = available.FirstOrDefault(d => d.Id == selected);
            if (device != null) { defaults.Name = device.ModelName ?? device.Name; defaults.IconKey = device.IconKey ?? defaults.IconKey; }
            current.Name = defaults.Name; current.ColorHex = defaults.ColorHex; current.IconKey = defaults.IconKey; current.IconFile = ""; LoadDevice();
        }
        void BuildAlerts(Control page)
        {
            LabelAt(page, "Escolha o dispositivo e os avisos", 24, 22, 650);
            ComboBox picker = Combo(page, 24, 56, 650); picker.AccessibleName = "Dispositivo dos avisos";
            foreach (DeviceView device in available) picker.Items.Add(new DeviceChoice { Id = device.Id, Name = device.ModelName ?? device.Name });
            CheckBox low = Check(page, "Bateria baixa", 24, 113, true);
            NumericUpDown threshold = new NumericUpDown { Minimum = 5, Maximum = 50, Value = 20, Increment = 5, Location = new Point(210, 110), Size = new Size(66, 28), BackColor = Theme.Surface, ForeColor = Theme.Ink }; page.Controls.Add(threshold); LabelAt(page, "%", 284, 113, 25);
            CheckBox full = Check(page, "Avisar em 100%", 365, 113, true);
            DeviceStyle current = null; bool updating = false;
            picker.SelectedIndexChanged += (s, e) => { current = draft.StyleFor(((DeviceChoice)picker.SelectedItem).Id); updating = true; low.Checked = current.LowAlerts; full.Checked = current.FullAlerts; threshold.Value = current.LowThreshold; updating = false; };
            low.CheckedChanged += (s, e) => { if (!updating && current != null) current.LowAlerts = low.Checked; };
            full.CheckedChanged += (s, e) => { if (!updating && current != null) current.FullAlerts = full.Checked; };
            threshold.ValueChanged += (s, e) => { if (!updating && current != null) current.LowThreshold = (int)threshold.Value; };
            if (available.Length > 0) picker.SelectedIndex = 0;
            else { low.Enabled = full.Enabled = threshold.Enabled = false; }
            Label note = LabelAt(page, "Os controles gerais de avisos ficam no painel. Um aviso de bateria baixa só rearma após subir 5 pontos acima do limite escolhido.", 24, 205, 655); note.Size = new Size(655, 48); note.Font = new Font("Segoe UI", 9);
            CheckBox sound = Check(page, "Reproduzir som ao notificar", 24, 274, draft.NotificationSound); sound.CheckedChanged += (s, e) => draft.NotificationSound = sound.Checked;
            LabelAt(page, "Duração do aviso na tela", 24, 322, 230);
            NumericUpDown duration = new NumericUpDown { Minimum = 4, Maximum = 20, Value = draft.NotificationSeconds, Location = new Point(252, 319), Size = new Size(75, 28), BackColor = Theme.Surface, ForeColor = Theme.Ink }; duration.ValueChanged += (s, e) => draft.NotificationSeconds = (int)duration.Value; page.Controls.Add(duration); LabelAt(page, "segundos", 340, 322, 160);
            Button test = Theme.Button("Testar aviso com estas escolhas", false, (s, e) => owner.TestNotification(draft)); test.SetBounds(24, 381, 320, 38); page.Controls.Add(test);
        }
        void BuildPlacement(Control page)
        {
            LabelAt(page, "Escolha onde e como o aviso aparece", 24, 16, 660).ForeColor = Theme.Ink;
            LabelAt(page, "Monitor", 24, 49, 660);
            ComboBox monitor = Combo(page, 24, 75, 660); monitor.AccessibleName = "Monitor dos avisos";
            monitor.Items.Add(new MonitorChoice { Key = "cursor", Label = "Seguir o monitor do mouse" });
            monitor.Items.Add(new MonitorChoice { Key = "primary", Label = "Monitor principal" });
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++) monitor.Items.Add(new MonitorChoice { Key = screens[i].DeviceName, Label = "Monitor " + (i + 1) + " · " + screens[i].Bounds.Width + " × " + screens[i].Bounds.Height + (screens[i].Primary ? " · principal" : "") });
            int selectedMonitor = 1;
            for (int i = 0; i < monitor.Items.Count; i++) if (String.Equals(((MonitorChoice)monitor.Items[i]).Key, draft.NotificationMonitor, StringComparison.OrdinalIgnoreCase)) selectedMonitor = i;
            monitor.SelectedIndex = selectedMonitor;
            LabelAt(page, "Posição na tela", 24, 121, 312);
            NotificationPlacementPreview sample = new NotificationPlacementPreview { Options = draft, Location = new Point(373, 124), Size = new Size(310, 192) }; page.Controls.Add(sample);
            Button[] positions = new Button[NotificationLayout.Positions.Length];
            Action refreshPositions = () => { for (int i = 0; i < positions.Length; i++) { bool chosen = draft.NotificationPosition == NotificationLayout.Positions[i]; positions[i].BackColor = chosen ? Theme.Mint : Theme.Surface; positions[i].ForeColor = chosen ? Theme.Background : Theme.Ink; } sample.Invalidate(); };
            for (int i = 0; i < positions.Length; i++)
            {
                int index = i;
                positions[i] = Theme.Button(NotificationLayout.PositionLabels[i], false, (s, e) => { draft.NotificationPosition = NotificationLayout.Positions[index]; refreshPositions(); });
                positions[i].SetBounds(24 + i % 3 * 108, 151 + i / 3 * 55, 100, 47);
                positions[i].AccessibleName = "Posição do aviso: " + NotificationLayout.PositionDescriptions[i]; page.Controls.Add(positions[i]);
            }
            refreshPositions();
            LabelAt(page, "Tamanho do aviso", 373, 322, 310);
            TrackBar size = new TrackBar { Minimum = 75, Maximum = 175, SmallChange = 5, LargeChange = 25, TickFrequency = 25, Value = draft.NotificationScalePercent, Location = new Point(367, 348), Size = new Size(320, 38), BackColor = Theme.Background, TickStyle = TickStyle.None, AccessibleName = "Tamanho do aviso" }; page.Controls.Add(size);
            Label sizeLabel = LabelAt(page, "", 373, 385, 310);
            Action updateSize = () => { draft.NotificationScalePercent = size.Value; Rectangle bounds = NotificationLayout.Bounds(NotificationLayout.WorkArea(draft.NotificationMonitor), draft.NotificationPosition, size.Value); sizeLabel.Text = size.Value + "% · " + bounds.Width + " × " + bounds.Height + " pixels"; sample.Invalidate(); };
            size.ValueChanged += (s, e) => updateSize();
            monitor.SelectedIndexChanged += (s, e) => { draft.NotificationMonitor = ((MonitorChoice)monitor.SelectedItem).Key; updateSize(); };
            string[] presets = { "Pequeno", "Padrão", "Grande" }; int[] values = { 85, 100, 125 };
            for (int i = 0; i < presets.Length; i++) { int value = values[i]; Button preset = Theme.Button(presets[i], false, (s, e) => size.Value = value); preset.SetBounds(24 + i * 108, 331, 100, 34); page.Controls.Add(preset); }
            Button test = Theme.Button("Testar posição e tamanho", true, (s, e) => owner.TestNotification(draft)); test.SetBounds(24, 409, 316, 36); page.Controls.Add(test);
            updateSize();
        }
        void Save()
        {
            if (!DeviceStyle.ValidColor(hex.Text)) { MessageBox.Show(this, "Use uma cor no formato #RRGGBB, como #86B9FF.", Program.Title); hex.Focus(); return; }
            draft.Normalize();
            if (!owner.ApplySettings(draft, startup.Checked)) { MessageBox.Show(this, owner.ErrorHint, Program.Title); return; }
            DialogResult = DialogResult.OK; Close();
        }
        protected override void Dispose(bool disposing) { if (disposing) Icon.Dispose(); base.Dispose(disposing); }
    }
}
