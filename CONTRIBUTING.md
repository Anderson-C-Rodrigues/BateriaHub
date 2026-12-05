# Como contribuir

Você pode relatar um problema, melhorar a interface, revisar a documentação ou implementar suporte a outro dispositivo. Antes de começar uma mudança grande, abra uma issue para alinhar o escopo.

## Preparar o ambiente

Use Windows 10/11 x64 com .NET Framework 4.8 ou posterior da família 4.x e Git. Não há dependências NuGet. Os scripts usam o compilador em `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.

```powershell
.\build.ps1
.\scripts\test.ps1
& .\artifacts\build\BateriaHub.exe --panel
```

O app inicia normalmente na bandeja. Uma segunda execução abre a instância existente. Se outra cópia estiver rodando, encerre-a pelo menu da bandeja antes de testar uma compilação diferente.

## Estrutura

| Arquivo | Responsabilidade |
| --- | --- |
| `NativeHid.cs` | Enumeração e comunicação HID no Windows |
| `BatteryReaders.cs` | Validação dos protocolos, leitura HID de bateria e famílias Redragon permitidas |
| `BluetoothBattery.cs` | Leitura Win32 do serviço Battery Service em dispositivos BLE emparelhados |
| `CompatibilityForm.cs` | Diagnóstico por modelo/capacidades, sem exportar identidade bruta |
| `WindowsDevices.cs` | Descoberta de containers e propriedades de bateria/conexão do Windows, sem consultas USB a modelos desconhecidos |
| `Monitor.cs` | Decodificação, confirmação das leituras, estado e histórico |
| `Alerts.cs` | Política de avisos e persistência das preferências |
| `Customization.cs` | Aparência de cada dispositivo e imagens próprias |
| `NotificationLayout.cs` | Posição, monitor e tamanho dos avisos |
| `TrayApplication.cs` | Ciclo do app, bandeja e coordenação das janelas |
| `Dashboard.cs`, `SettingsForm.cs`, `PopupForms.cs` | Interface |
| `Tests.cs` | Verificações automatizadas sem consulta ao hardware |
| `scripts/` | Testes e empacotamento |

## Testar uma alteração

Execute `scripts/test.ps1` e confira o resultado. Acrescente testes quando houver novas regras de protocolo, transições de estado ou persistência. Não substitua leituras reais por dados de exemplo no fluxo normal.

Para uma mudança de USB ou bateria, valide também com o aparelho real:

1. Ligado, usando bateria, com uma leitura comparável ao software do fabricante.
2. Em repouso e desligado, sem exibir o último valor como se fosse ao vivo.
3. Carregando e completo, quando esses estados forem conhecidos.
4. Receptor removido e reconectado, incluindo a recuperação das leituras.

A CI roda em uma máquina sem os dispositivos. Teste automatizado aprovado não significa suporte físico confirmado.

Novos leitores precisam manter seleção estrita de VID/PID, interface, usage e tamanho do relatório. Um fornecedor de chips atende muitas marcas e protocolos. Não envie consultas de mouse a fones ou teclados só porque compartilham VID. O leitor padrão HID consulta apenas Feature de bateria; a lista de diagnóstico consulta descritores, sem capturar input do usuário. No Bluetooth, valide a estrutura Win32 e force leitura do dispositivo para não confundir cache do pareamento com conexão viva.

Para a leitura genérica, teste também: sem Bluetooth disponível; aparelho emparelhado e desconectado; conexão sem propriedade de bateria; porcentagens 0/100 e sentinelas 101/255; reconexão com a mesma personalização; mais de dois aparelhos; ocultar e reexibir; falha ou demora do catálogo do Windows. Não use apenas presença no PnP como prova de conexão. A identidade local usa um hash do container, agrupando interfaces do mesmo dispositivo e evitando registrar o identificador bruto no perfil.

## Adicionar um dispositivo

Documente VID/PID, interface, usage page, usage, comprimentos de relatório, comando de consulta e formato da resposta. Cite a fonte técnica e a licença de qualquer código reutilizado. Confirme que o comando consulta bateria, sem alterar configuração ou firmware.

IDs compartilhados não bastam para identificar um modelo. Trate relatórios desconhecidos como desconhecidos; não adivinhe porcentagem, carga ou conexão. Identifique separadamente o que foi capturado em hardware e o que foi apenas implementado com base em documentação.

## Enviar uma contribuição

Crie uma branch, faça uma mudança focada e abra um pull request explicando o comportamento antes/depois e como foi validado. Mudanças propostas devem ser compatíveis com a licença MIT do projeto.

Não envie `data`, diagnósticos pessoais, arquivos de imagem privados, binários locais ou cópias de releases. O `.gitignore` cobre esses arquivos, mas revise o conteúdo do commit antes de enviar.

## Publicar uma versão

Atualize `VERSION` e `CHANGELOG.md`. O script de pacote compila uma cópia isolada, roda os testes e gera ZIP e checksums em `artifacts/releases`.

No GitHub, a execução manual do workflow **Windows build and release**, com `publish` ativado, publica a versão correspondente a `VERSION`. O workflow recusa sobrescrever uma release existente. Um push de tag `v*` também pode publicar, desde que a tag coincida com a versão do código.
