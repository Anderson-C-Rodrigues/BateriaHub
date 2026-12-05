# Créditos e referências técnicas

O BateriaHub usa as bibliotecas do .NET Framework e APIs do Windows, fornecidas pelo sistema. Não inclui runtime .NET, bibliotecas NuGet ou executáveis dos projetos abaixo.

## Protocolos consultados

- [G321 Studio](https://github.com/gleyssonsc/g321-studio), de gleyssonsc: referência MIT para a consulta de bateria do G321 LIGHTSPEED na coleção HID `FF00:0212`.
- [BatteryHub — Logitech G321](https://github.com/ferloom/Wireless-Device-Battery-Monitor/blob/main/src/drivers/logitech_g321.rs): documentação dos bytes da consulta e da resposta.
- [BatteryTray — Xenta](https://github.com/qu1ncky/BatteryTray/blob/main/src/providers/xenta.rs): comportamento das mensagens espontâneas do receptor e confirmação em duas leituras.
- [DELUX M900 para Omarchy](https://github.com/AeonArcHQ/omarchy-delux-m900): referência sobre carregamento, carga completa e porcentagem congelada durante a carga.

Esses projetos mantêm suas próprias licenças. As referências são fornecidas para explicar as fontes dos fatos de protocolo. O pacote do BateriaHub não redistribui os respectivos programas, assets ou runtimes.

## Protocolos Redragon e padrões de bateria

- [Documentação Areson](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/7a1953deeafa6214f113d00bb00c77d9d08c7b90/docs/areson.md): formato GetPower, conexão, checksum e escala de dez nos receptores FA07/FA08.
- [Redragon M916 Pro para Omarchy](https://github.com/EliottV17/redragon-battery-omarchy), referência MIT: IDs Compx F55D/F55E, porcentagem, checksum e estado de carga. O leitor C# desta versão inclui apenas os receptores F55D/F5D5 e não redistribui o programa Python.
- [OpenMouse: testes M690 Pro](https://github.com/OpenMouse-Project/mouse-protocol/blob/28c2ec52face32318f732a00892b6f136e08290c/docs/redragon-m690-pro-testing.md): relatórios Feature 5 de oito bytes, comandos de conexão/status e limites do receptor Sinowealth.
- [Notas Evision/M999](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/blob/7a1953deeafa6214f113d00bb00c77d9d08c7b90/src/drivers/redragon_evision.cpp): campos observados da consulta de bateria e confirmação por sequência.
- [Battery Service, Bluetooth SIG](https://www.bluetooth.com/specifications/specs/battery-service/) e [BluetoothGATTGetCharacteristicValue, Microsoft](https://learn.microsoft.com/en-us/windows/win32/api/bluetoothleapis/nf-bluetoothleapis-bluetoothgattgetcharacteristicvalue): leitura padrão Bluetooth LE.
- [HID Usage Tables, USB-IF](https://www.usb.org/hid) e [HidP_GetUsageValue, Microsoft](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/hidpi/nf-hidpi-hidp_getusagevalue): significado e extração do Battery Strength.

As integrações são implementações próprias em C# dos formatos de protocolo. Os projetos de referência mantêm suas licenças; seus programas, código-fonte, imagens e runtimes não integram o pacote distribuído. As referências de hardware de terceiros não são apresentadas como testes feitos no BateriaHub.

## APIs do Windows

A descoberta genérica consulta APIs e propriedades do sistema, implementadas em código próprio:

- [System.Devices.BatteryLife](https://learn.microsoft.com/en-us/windows/win32/properties/props-system-devices-batterylife) e [ChargingState](https://learn.microsoft.com/en-us/windows/win32/properties/props-system-devices-chargingstate): tipos e valores de bateria/carga.
- [Propriedades de informação de dispositivos](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/device-information-properties): containers e estado de conexão.
- [SetupDiGetDevicePropertyW](https://learn.microsoft.com/en-us/windows/win32/api/setupapi/nf-setupapi-setupdigetdevicepropertyw) e [ShellFolderItem.ExtendedProperty](https://learn.microsoft.com/en-us/windows/win32/shell/shellfolderitem-extendedproperty): consulta das propriedades.

O fallback opcional de bateria Bluetooth usa uma propriedade do driver sem contrato público documentado; sua ausência resulta em bateria não informada, sem estimativa de porcentagem.

Os ícones internos do BateriaHub são desenhos geométricos produzidos pelo próprio aplicativo. Imagens que uma pessoa importar ficam em sua instalação e não fazem parte da distribuição.

## Marcas

Logitech, LIGHTSPEED, DELUX, Microsoft e Windows pertencem a seus respectivos titulares. Os nomes identificam os dispositivos e o sistema compatíveis. O BateriaHub é independente, sem afiliação, patrocínio ou endosso dessas empresas.
