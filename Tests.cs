using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BateriaHub
{
    internal static class Tests
    {
        public static int Run(string output)
        {
            List<string> results = new List<string>();
            try
            {
                Action<bool, string> check = (ok, name) => { if (!ok) throw new Exception(name); results.Add("PASS " + name); };
                check(DeviceDiscovery.Percentage((byte)0) == 0 && DeviceDiscovery.Percentage((uint)100) == 100, "Windows: aceita porcentagens reais inclusive zero e cem");
                check(DeviceDiscovery.Percentage(101) == null && DeviceDiscovery.Percentage((byte)255) == null && DeviceDiscovery.Percentage(-1) == null, "Windows: descarta sentinelas e porcentagens invalidas");
                check(DeviceDiscovery.Percentage(null) == null && DeviceDiscovery.Percentage("") == null && DeviceDiscovery.Percentage("50") == null && DeviceDiscovery.Percentage(false) == null, "Windows: propriedade ausente ou texto nunca vira bateria zero");
                check(DeviceDiscovery.Charging((byte)1) == ChargeState.Charging && DeviceDiscovery.Charging((byte)0) == ChargeState.OnBattery && DeviceDiscovery.Charging((byte)2) == ChargeState.Unknown && DeviceDiscovery.Charging(null) == ChargeState.Unknown, "Windows: carga desconhecida nao e confundida com carregamento");
                string genericId = DeviceDiscovery.StableId("{AABBCCDD-1122-3344-5566-778899AABBCC}");
                check(genericId == DeviceDiscovery.StableId("{aabbccdd-1122-3344-5566-778899aabbcc}") && genericId != DeviceDiscovery.StableId("outro-aparelho") && !genericId.Contains("aabbccdd"), "Identidade estavel separa aparelhos sem salvar identificador bruto");
                check(DeviceDiscovery.Container("00000000-0000-0000-ffff-ffffffffffff") == null && DeviceDiscovery.Container("invalido") == null, "Catalogo exclui container do proprio computador e identidades invalidas");
                check(DeviceDiscovery.Known("HID\\VID_046D&PID_0B39&MI_03") == "g321" && DeviceDiscovery.Known("USB\\VID_1D57&PID_FA65") == "m900" && DeviceDiscovery.Known("USB\\VID_1D57&PID_9999") == null, "Catalogo reconhece integracoes exatas sem capturar outro receptor da marca");
                check(!DeviceDiscovery.Relevant("Computer.Desktop", false, 70) && !DeviceDiscovery.Relevant("Display.Monitor Audio", false, null) && !DeviceDiscovery.Relevant("Input.Keyboard", false, null) && DeviceDiscovery.Relevant("Audio.Headphone", true, 40), "Descoberta filtra computador, monitores e inclui perifericos");
                check(!DeviceDiscovery.Relevant("Input.Keyboard Input.Mouse", false, null) && !DeviceDiscovery.Relevant("Audio.Headphone", false, null), "Filtro exclui teclado, mouse e audio USB sem bateria ou Bluetooth");
                check(DeviceDiscovery.Relevant("Input.Keyboard", true, null) && DeviceDiscovery.Relevant("Input.Mouse", false, 0), "Filtro preserva Bluetooth e bateria real em zero por cento");
                DeviceView trayCandidate = new DeviceView { Id = "win-other", Receiver = true, Online = true, Style = new DeviceStyle { Name = "Mouse sem fio", IconKey = "mouse" } };
                check(!DeviceDiscovery.ShowTrayDevice(trayCandidate), "Nome e icone personalizados nao criam bandeja para aparelho sem bateria");
                trayCandidate.Level = 0;
                check(DeviceDiscovery.ShowTrayDevice(trayCandidate), "Bateria em zero ainda possui icone individual");
                trayCandidate.Online = false; trayCandidate.LastLevel = 80;
                check(!DeviceDiscovery.ShowTrayDevice(trayCandidate), "Leitura antiga de aparelho desconectado nao ocupa a bandeja");
                trayCandidate.Online = true; trayCandidate.Level = null; trayCandidate.Charge = ChargeState.Charging;
                check(DeviceDiscovery.ShowTrayDevice(trayCandidate), "Carregamento confirmado pode ter icone sem porcentagem");
                trayCandidate.Style.Hidden = true;
                check(!DeviceDiscovery.ShowTrayDevice(trayCandidate), "Dispositivo oculto nunca reaparece na bandeja");
                trayCandidate = new DeviceView { Id = "m900", Receiver = true };
                check(DeviceDiscovery.ShowTrayDevice(trayCandidate), "Receptor sem fio integrado mantem icone enquanto o mouse dorme");
                trayCandidate.Receiver = false;
                check(!DeviceDiscovery.ShowTrayDevice(trayCandidate) && !DeviceDiscovery.ShowTrayDevice(null), "Receptor removido e entradas vazias nao deixam icones individuais");
                DeviceData generic = new DeviceData(genericId, "Teclado Bluetooth");
                WindowsDevice reading = new WindowsDevice { Connected = true, Level = 64, Transport = "Bluetooth", Source = "Windows", IconKey = "keyboard" };
                generic.ApplyWindows(reading);
                check(generic.View().Online && generic.View().Level == 64 && generic.View().Transport == "Bluetooth", "Dispositivo de outra marca apresenta a leitura do Windows");
                reading.Connected = false; reading.Level = 100; generic.ApplyWindows(reading);
                check(!generic.View().Online && generic.View().Level == null && generic.View().LastLevel == 64 && new AlertPolicy(null).Evaluate(generic.View(), true, true).Count == 0, "Bluetooth desconectado nao apresenta cache como leitura atual nem avisa cem");
                reading.Connected = null; generic.ApplyWindows(reading);
                check(!generic.View().Online && generic.View().Level == null, "Descobrir um dispositivo nao confirma sua conexao");
                reading.Connected = true; reading.Level = null; reading.Charge = ChargeState.Unknown; generic.ApplyWindows(reading);
                check(generic.View().Online && generic.View().Level == null && generic.View().Status == "Bateria não informada" && new AlertPolicy(null).Evaluate(generic.View(), true, true).Count == 0, "Aparelho detectado sem bateria disponivel nao gera valor ou alerta ficticio");
                reading.Level = 13; reading.Charge = ChargeState.Charging; generic.ApplyWindows(reading);
                check(generic.View().ExternalPower && new AlertPolicy(null).Evaluate(generic.View(), true, true).Count == 0, "Carregamento informado pelo Windows suprime aviso de bateria baixa");
                generic.LastSeen = DateTime.UtcNow.AddSeconds(-90);
                check(!generic.View().Online && generic.View().Level == null, "Leitura do Windows expira quando a descoberta para de atualizar");
                Preferences genericPreferences = new Preferences();
                DeviceView genericView = generic.View(); DeviceStyle genericStyle = genericPreferences.StyleFor(genericView);
                check(genericStyle.Name == "Teclado Bluetooth" && genericStyle.IconKey == "keyboard", "Personalizacao usa nome e tipo do aparelho descoberto");
                genericStyle.Name = "Meu teclado"; genericStyle.Hidden = true; genericStyle.LowThreshold = 30;
                Preferences genericCopy = genericPreferences.Copy();
                check(genericCopy.StyleFor(genericId).Name == "Meu teclado" && genericCopy.StyleFor(genericId).Hidden && genericCopy.StyleFor(genericId).LowThreshold == 30, "Aparelho dinamico preserva nome, ocultacao e limites ao copiar preferencias");
                check(DeviceStyle.Default("aparelho-novo").Name == "Dispositivo" && DeviceStyle.Default("aparelho-novo").IconKey == "battery", "Aparelho desconhecido nunca recebe nome ou icone do M900");
                byte[] g = new byte[61]; g[0] = 0x27; g[1] = 0x2B; g[3] = 0x0B; g[14] = 77;
                check(Protocol.Headset(g) == 77, "G321: percentual do pacote correto");
                g[14] = 0; check(Protocol.Headset(g) == 0, "G321: zero e uma leitura valida");
                g[14] = 100; check(Protocol.Headset(g) == 100, "G321: carga completa");
                g[14] = 101; check(Protocol.Headset(g) == null, "G321: rejeita percentual fora da faixa");
                g[14] = 80; g[1] = 0x2C; check(Protocol.Headset(g) == null, "G321: rejeita outro comando");
                check(Protocol.Headset(new byte[14]) == null && Protocol.Headset(null) == null, "G321: rejeita pacote truncado");
                byte[] m = { 3, 0x50, 0x41, 1, 62 };
                check(Protocol.Mouse(m).Level == 62, "DELUX: modelo 50 evento 41");
                m[1] = 0x30; m[2] = 0x40; check(Protocol.Mouse(m).Level == 62, "DELUX: modelo 30 evento 40");
                m[4] = 0; check(Protocol.Mouse(m) == null, "DELUX: zero inicial nao vira bateria vazia");
                m[4] = 101; check(Protocol.Mouse(m) == null, "DELUX: rejeita percentual invalido");
                m[3] = 3; m[4] = 100; check(Protocol.Mouse(m).Power && Protocol.Mouse(m).Level == null, "DELUX: carga nao exibe porcentagem congelada");
                m[1] = 0x99; check(Protocol.Mouse(m) == null, "DELUX: rejeita modelo desconhecido");
                check(Protocol.Mouse(new byte[4]) == null, "DELUX: rejeita pacote truncado");
                DateTime now = DateTime.UtcNow;
                MouseTracker tracker = new MouseTracker();
                check(tracker.Observe(new MouseFrame { Level = 100, Model = 0x50 }, now) == null, "DELUX: nao aceita 100% inicial sem confirmacao");
                check(tracker.Observe(new MouseFrame { Level = 62, Model = 0x50 }, now.AddSeconds(2)) == null, "DELUX: primeira leitura real aguarda confirmacao");
                check(tracker.Observe(new MouseFrame { Level = 62, Model = 0x50 }, now.AddSeconds(4)).Level == 62, "DELUX: confirma duas leituras consecutivas");
                check(tracker.Observe(new MouseFrame { Level = 100, Model = 0x50 }, now.AddSeconds(30)) == null, "DELUX: reconexao exige nova confirmacao");
                DeviceData device = new DeviceData("m900", "Mouse"); device.Receiver = true; device.Receive(62, false);
                check(device.View().Online && device.View().Level == 62, "Leitura recente fica online");
                device.LastSeen = now.AddSeconds(-20);
                check(!device.View().Online && device.View().Level == null && device.View().LastLevel == 62, "Leitura antiga vira historico, nunca bateria ao vivo");
                device.Receiver = false; check(!device.View().Online, "Receptor removido fica offline");
                m[1] = 0x50; m[3] = 2; m[4] = 79;
                MouseFrame charged = Protocol.Mouse(m);
                check(charged.Charge == ChargeState.Full && charged.Level == 100, "DELUX: estado 2 confirma carga completa mesmo com percentual antigo");
                m[3] = 3; check(Protocol.Mouse(m).Charge == ChargeState.Charging && Protocol.Mouse(m).Level == null, "DELUX: estado 3 indica carregamento sem inventar percentual");
                MouseTracker powerTracker = new MouseTracker();
                check(powerTracker.Observe(charged, now) == null && powerTracker.Observe(charged, now.AddSeconds(2)) != null, "DELUX: carga completa tambem exige duas confirmacoes");
                DeviceData mouseCharging = new DeviceData("m900", "Mouse"); mouseCharging.Receiver = true; mouseCharging.Receive(null, ChargeState.Charging, false);
                check(mouseCharging.View().Charge == ChargeState.Charging && mouseCharging.View().ExternalPower && !mouseCharging.View().Level.HasValue, "Estado de carga chega ao painel sem percentual congelado");
                mouseCharging.LastSeen = now.AddSeconds(-20);
                check(mouseCharging.View().Charge == ChargeState.Unknown && !mouseCharging.View().ExternalPower, "Carga antiga nao permanece ativa apos perder o sinal");
                HeadsetChargeTracker trend = new HeadsetChargeTracker();
                check(!trend.Observe(60, now) && !trend.Observe(61, now.AddSeconds(30)), "G321: uma subida isolada nao confirma carregamento");
                check(trend.Observe(62, now.AddSeconds(60)), "G321: duas subidas sustentam carregamento estimado");
                check(!trend.Observe(61, now.AddSeconds(90)), "G321: queda da bateria cancela estimativa de carga");
                trend = new HeadsetChargeTracker(); trend.Observe(60, now); trend.Observe(61, now.AddSeconds(30)); trend.Observe(62, now.AddSeconds(60));
                check(!trend.IsCharging(now.AddMinutes(7)), "G321: estimativa expira sem novas subidas");
                trend = new HeadsetChargeTracker(); trend.Observe(60, now); trend.Observe(61, now.AddSeconds(30));
                check(!trend.Observe(62, now.AddMinutes(8)), "G321: nao infere carga atraves de um intervalo sem leituras");
                trend = new HeadsetChargeTracker(); trend.Observe(60, now); trend.Observe(61, now.AddSeconds(30));
                check(!trend.Observe(90, now.AddSeconds(60)), "G321: salto de calibracao nao confirma carga");
                DeviceView live = new DeviceView { Id = "g321", Name = "Fone", Online = true, Level = 100, Charge = ChargeState.Full };
                AlertPolicy policy = new AlertPolicy(null);
                check(policy.Evaluate(live, true, true).Count == 1 && policy.Evaluate(live, true, true).Count == 0, "Aviso de 100% dispara uma vez e nao repete a cada consulta");
                live.Level = 99; live.Charge = ChargeState.Unknown; policy.Evaluate(live, true, true); live.Level = 100;
                check(policy.Evaluate(live, true, true).Count == 0, "Oscilacao 100-99-100 nao gera avisos repetidos");
                live.Level = 95; policy.Evaluate(live, true, true); live.Level = 100;
                check(policy.Evaluate(live, true, true).Count == 1, "Novo ciclo de carga rearma o aviso de 100%");
                AlertPolicy disabled = new AlertPolicy(null);
                check(disabled.Evaluate(live, true, false).Count == 0 && disabled.Evaluate(live, true, true).Count == 1, "Preferencia permite desativar e reativar o aviso de carga completa");
                live.Online = false;
                check(new AlertPolicy(null).Evaluate(live, true, true).Count == 0, "Leitura antiga de 100% nao gera notificacao");
                live.Online = true; live.Level = null; live.LastLevel = 100; live.Charge = ChargeState.Charging; live.ExternalPower = true;
                check(new AlertPolicy(null).Evaluate(live, true, true).Count == 0, "Mouse carregando com ultimo percentual de 100% nao gera falso aviso");
                live.Level = 18; live.Charge = ChargeState.OnBattery; live.ExternalPower = false;
                AlertPolicy lowPolicy = new AlertPolicy(null);
                check(lowPolicy.Evaluate(live, true, true).Count == 1 && lowPolicy.Evaluate(live, true, true).Count == 0, "Aviso de bateria baixa nao repete");
                live.Level = 26; lowPolicy.Evaluate(live, true, true); live.Level = 18;
                check(lowPolicy.Evaluate(live, true, true).Count == 1, "Aviso baixo rearma apos superar 25%");
                Preferences persisted = new Preferences { AlertHistory = policy.Memory };
                string json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(persisted);
                Preferences restored = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Preferences>(json);
                live.Level = 100; live.Charge = ChargeState.Full;
                check(new AlertPolicy(restored.AlertHistory).Evaluate(live, true, true).Count == 0, "Reiniciar o app preserva o aviso ja emitido");
                DeviceStyle appearance = DeviceStyle.Default("g321"); appearance.Name = "  Meu\n  Fone\t  "; appearance.ColorHex = "#ff80aa"; appearance.IconKey = "gamepad"; appearance.Normalize("g321");
                check(appearance.Name == "Meu Fone" && appearance.ColorHex == "#FF80AA" && appearance.IconKey == "gamepad", "Personalizacao normaliza nomes e preserva cor RGB e icone escolhidos");
                appearance.Name = new string('A', 31) + "😀"; appearance.Normalize("g321");
                check(appearance.Name.Length <= 32 && !Char.IsHighSurrogate(appearance.Name[appearance.Name.Length - 1]), "Nome longo nao corta um emoji no meio");
                appearance.Name = " "; appearance.ColorHex = "nao-e-cor"; appearance.IconKey = "desconhecido"; appearance.IconFile = "..\\arquivo.png"; appearance.LowThreshold = 200; appearance.Normalize("g321");
                check(appearance.Name == "Logitech G321" && appearance.ColorHex == "#70E6B8" && appearance.IconKey == "headset" && appearance.IconFile == "" && appearance.LowThreshold == 50, "Configuracoes invalidas recuperam padroes e limites seguros");
                check(IconAssets.SafePath("..\\externo.png") == null && IconAssets.SafePath("C:\\externo.png") == null, "Icones personalizados nao aceitam caminhos externos salvos no perfil");
                check(DeviceStyle.ValidColor("#000000") && DeviceStyle.ValidColor("#FFFFFF") && !DeviceStyle.ValidColor("#GGGGGG"), "Seletor aceita qualquer RGB valido");
                DeviceStyle opaque = DeviceStyle.Default("g321"); opaque.ColorHex = "#FF80AA";
                check(opaque.Color.A == 255 && Theme.VisibleColor(opaque.Color).A == 255, "Cores RGB da personalizacao sao opacas na interface");
                appearance.ColorHex = "#000000"; appearance.Normalize("g321");
                check(appearance.ColorHex == "#000000" && Theme.VisibleColor(appearance.Color).R > 100, "Cor escura fica salva e ganha contraste somente na exibicao");
                Preferences oldSettings = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Preferences>("{\"Alerts\":false,\"FullAlerts\":true}"); oldSettings.Normalize();
                check(!oldSettings.Alerts && oldSettings.FullAlerts && oldSettings.StyleFor("m900").IconKey == "mouse" && oldSettings.NotificationSeconds == 8, "Migracao preserva escolhas antigas e preenche a personalizacao");
                Preferences copied = oldSettings.Copy(); copied.StyleFor("g321").Name = "Novo nome"; copied.StyleFor("g321").ColorHex = "#123456";
                check(oldSettings.StyleFor("g321").Name == "Logitech G321", "Previa e cancelamento nao alteram a personalizacao ativa");
                live.Online = true; live.Level = 28; live.Charge = ChargeState.OnBattery; live.ExternalPower = false;
                check(new AlertPolicy(null).Evaluate(live, true, true, 30).Count == 1 && new AlertPolicy(null).Evaluate(live, true, true, 20).Count == 0, "Cada dispositivo pode usar um limite diferente para bateria baixa");
                AlertPolicy customThreshold = new AlertPolicy(null); customThreshold.Evaluate(live, true, true, 30); live.Level = 34; customThreshold.Evaluate(live, true, true, 30); live.Level = 28;
                check(customThreshold.Evaluate(live, true, true, 30).Count == 0, "Limite personalizado mantem a protecao contra avisos repetidos");
                live.Level = 36; customThreshold.Evaluate(live, true, true, 30); live.Level = 28;
                check(customThreshold.Evaluate(live, true, true, 30).Count == 1, "Limite personalizado rearma apos subir cinco pontos acima dele");
                check(new AlertPolicy(null).Evaluate(live, false, true, 30).Count == 0, "Aviso de bateria baixa pode ser desativado por dispositivo");
                live.Level = 100; live.Charge = ChargeState.Full; AlertPolicy renamed = new AlertPolicy(null); renamed.Evaluate(live, true, true); live.Name = "Nome personalizado";
                check(renamed.Evaluate(live, true, true).Count == 0, "Renomear o dispositivo nao duplica o aviso de carga completa");
                check(new AlertPolicy(null).Evaluate(live, true, true)[0].Message.Contains("Nome personalizado"), "Notificacoes usam o nome personalizado");
                Preferences limits = new Preferences { NotificationSeconds = 999 }; limits.RecentAlerts.Add(null); for (int i = 0; i < 70; i++) limits.RecentAlerts.Add(new NotificationEntry { Title = "Aviso" }); limits.Normalize();
                check(limits.NotificationSeconds == 20 && limits.RecentAlerts.Count == 50, "Duracao e historico de avisos ficam limitados");
                check(NotificationHistoryForm.CsvCell("Fone \"Azul\"") == "\"Fone \"\"Azul\"\"\"" && NotificationHistoryForm.CsvCell("=1+1").StartsWith("\"'"), "Exportacao CSV preserva aspas e trata nomes que parecem formulas");
                System.Drawing.Rectangle desktop = new System.Drawing.Rectangle(0, 0, 1920, 1040);
                System.Drawing.Rectangle usualToast = NotificationLayout.Bounds(desktop, "bottom-right", 100);
                check(usualToast == new System.Drawing.Rectangle(1516, 900, 386, 122), "Aviso padrao preserva o tamanho e o canto inferior direito");
                check(NotificationLayout.Bounds(desktop, "top-left", 100).Location == new System.Drawing.Point(18, 18), "Aviso pode ser fixado no canto superior esquerdo");
                check(NotificationLayout.Bounds(desktop, "center", 100).Location == new System.Drawing.Point(767, 459), "Aviso pode ser centralizado na area util");
                check(NotificationLayout.Positions.All(p => desktop.Contains(NotificationLayout.Bounds(desktop, p, 175))), "Todas as nove posicoes ficam dentro da area util, mesmo no maior tamanho");
                check(NotificationLayout.Bounds(desktop, "top-center", 150).Size == new System.Drawing.Size(579, 183), "Tamanho personalizado aumenta largura e altura na mesma proporcao");
                System.Drawing.Rectangle negativeMonitor = new System.Drawing.Rectangle(-1920, -100, 1920, 1040);
                check(negativeMonitor.Contains(NotificationLayout.Bounds(negativeMonitor, "middle-right", 125)) && NotificationLayout.Bounds(negativeMonitor, "top-left", 100).Location == new System.Drawing.Point(-1902, -82), "Monitores posicionados a esquerda ou acima usam coordenadas corretas");
                System.Drawing.Rectangle tinyMonitor = new System.Drawing.Rectangle(50, 70, 100, 60);
                check(NotificationLayout.Positions.All(p => tinyMonitor.Contains(NotificationLayout.Bounds(tinyMonitor, p, 175))), "Avisos grandes se ajustam a telas menores sem sair dos limites");
                string[] monitorKeys = { "DISPLAY1", "DISPLAY2" };
                check(NotificationLayout.MonitorKey("cursor", monitorKeys, "DISPLAY2", "DISPLAY1") == "DISPLAY2", "Aviso pode acompanhar o monitor do mouse");
                check(NotificationLayout.MonitorKey("DISPLAY2", monitorKeys, "DISPLAY1", "DISPLAY1") == "DISPLAY2", "Monitor fixo nao muda quando o mouse vai para outra tela");
                check(NotificationLayout.MonitorKey("DISPLAY3", monitorKeys, "DISPLAY2", "DISPLAY1") == "DISPLAY1", "Monitor desconectado faz o aviso voltar ao monitor principal");
                check(NotificationLayout.EntranceOffset("top-left", 22) < 0 && NotificationLayout.EntranceOffset("bottom-right", 22) > 0 && NotificationLayout.EntranceOffset("center", 22) == 0, "Animacao acompanha a posicao escolhida");
                check(oldSettings.NotificationPosition == "bottom-right" && oldSettings.NotificationMonitor == "cursor" && oldSettings.NotificationScalePercent == 100, "Preferencias antigas mantem a posicao e o tamanho anteriores");
                Preferences badPlacement = new Preferences { NotificationPosition = "inexistente", NotificationMonitor = " ", NotificationScalePercent = 999 }; badPlacement.Normalize();
                check(badPlacement.NotificationPosition == "bottom-right" && badPlacement.NotificationMonitor == "cursor" && badPlacement.NotificationScalePercent == 175, "Posicao e escala invalidas sao normalizadas");
                string testFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-state-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(testFolder);
                string originalIconRoot = IconAssets.Root;
                try
                {
                    string prefsPath = Path.Combine(testFolder, "settings.json");
                    Preferences saved = new Preferences(); saved.StyleFor("g321").Name = "Meu fone"; saved.StyleFor("g321").ColorHex = "#EE6688"; saved.StyleFor("g321").IconKey = "star"; saved.SeparateTrayIcons = true; saved.NotificationPosition = "top-left"; saved.NotificationMonitor = "DISPLAY2"; saved.NotificationScalePercent = 140; saved.Save(prefsPath);
                    Preferences loaded = Preferences.Load(prefsPath);
                    check(loaded.StyleFor("g321").Name == "Meu fone" && loaded.StyleFor("g321").ColorHex == "#EE6688" && loaded.StyleFor("g321").IconKey == "star" && loaded.SeparateTrayIcons, "Nome, cor, icone e modo da bandeja sobrevivem ao reiniciar");
                    check(loaded.NotificationPosition == "top-left" && loaded.NotificationMonitor == "DISPLAY2" && loaded.NotificationScalePercent == 140, "Posicao, monitor e tamanho do aviso sobrevivem ao reiniciar");
                    loaded.StyleFor("g321").Name = "Outro nome"; loaded.Save(prefsPath); File.WriteAllText(prefsPath, "arquivo-invalido");
                    check(Preferences.Load(prefsPath).StyleFor("g321").Name == "Meu fone", "Arquivo de configuracao danificado recupera a copia anterior");
                    IconAssets.Root = Path.Combine(testFolder, "icons"); string imagePath = Path.Combine(testFolder, "original.png");
                    using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(60, 30)) using (System.Drawing.Graphics graphics = System.Drawing.Graphics.FromImage(image)) { graphics.Clear(System.Drawing.Color.Red); image.Save(imagePath, System.Drawing.Imaging.ImageFormat.Png); }
                    string imported = IconAssets.Import(imagePath); File.Delete(imagePath); System.Drawing.Image iconImage = IconAssets.Get(imported);
                    check(iconImage != null && iconImage.Width == 128 && iconImage.Height == 128, "Importacao copia o icone e funciona sem o arquivo original");
                    check(((System.Drawing.Bitmap)iconImage).GetPixel(0, 0).A == 0, "Icone importado preserva transparencia e proporcao");
                    string widePath = Path.Combine(testFolder, "grande.png"); using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(4097, 1)) image.Save(widePath, System.Drawing.Imaging.ImageFormat.Png);
                    bool rejected = false; try { IconAssets.Import(widePath); } catch (InvalidOperationException) { rejected = true; }
                    check(rejected, "Importacao rejeita dimensoes acima do limite");
                }
                finally { IconAssets.Clear(); IconAssets.Root = originalIconRoot; Directory.Delete(testFolder, true); }
                File.WriteAllLines(output, results); return 0;
            }
            catch (Exception ex) { results.Add("FAIL " + ex.Message); File.WriteAllLines(output, results); return 1; }
        }
    }
}
