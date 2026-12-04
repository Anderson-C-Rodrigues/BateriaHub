# Créditos e referências técnicas

O BateriaHub usa as bibliotecas do .NET Framework e APIs do Windows, fornecidas pelo sistema. Não inclui runtime .NET, bibliotecas NuGet ou executáveis dos projetos abaixo.

## Protocolos consultados

- [G321 Studio](https://github.com/gleyssonsc/g321-studio), de gleyssonsc: referência MIT para a consulta de bateria do G321 LIGHTSPEED na coleção HID `FF00:0212`.
- [BatteryHub — Logitech G321](https://github.com/ferloom/Wireless-Device-Battery-Monitor/blob/main/src/drivers/logitech_g321.rs): documentação dos bytes da consulta e da resposta.
- [BatteryTray — Xenta](https://github.com/qu1ncky/BatteryTray/blob/main/src/providers/xenta.rs): comportamento das mensagens espontâneas do receptor e confirmação em duas leituras.
- [DELUX M900 para Omarchy](https://github.com/AeonArcHQ/omarchy-delux-m900): referência sobre carregamento, carga completa e porcentagem congelada durante a carga.

Esses projetos mantêm suas próprias licenças. As referências são fornecidas para explicar as fontes dos fatos de protocolo. O pacote do BateriaHub não redistribui os respectivos programas, assets ou runtimes.

Os ícones internos do BateriaHub são desenhos geométricos produzidos pelo próprio aplicativo. Imagens que uma pessoa importar ficam em sua instalação e não fazem parte da distribuição.

## Marcas

Logitech, LIGHTSPEED, DELUX, Microsoft e Windows pertencem a seus respectivos titulares. Os nomes identificam os dispositivos e o sistema compatíveis. O BateriaHub é independente, sem afiliação, patrocínio ou endosso dessas empresas.
