# BateriaHub

**A bateria do seu fone e do seu mouse na bandeja do Windows.**

O BateriaHub detecta periféricos do computador e acompanha a bateria quando o **Windows disponibiliza a porcentagem**. Também tem leitura direta do **Logitech G321 LIGHTSPEED** e do **DELUX M900 Pro** pelos receptores USB. Mostra as leituras em um painel ou resumo compacto e avisa quando é hora de recarregar ou quando a bateria chega a 100%.

A versão 0.3 acrescenta **Bluetooth Battery Service**, **HID Battery Strength** e leitores para quatro famílias de receptores **Redragon**. Inclui **Testar compatibilidade.cmd** e um [guia para testar em outro PC](TESTE_EM_OUTRO_PC.md), sem precisar saber o modelo antes.

Funciona localmente, sem conta, sem servidor e sem precisar manter o G HUB ou o software da DELUX abertos.

[Baixar para Windows](https://github.com/Anderson-C-Rodrigues/BateriaHub/releases/tag/v0.3.0) · [Guia de uso](LEIA-ME.md) · [English](README.en.md) · [Contribuir](CONTRIBUTING.md)

> A detecção de um aparelho não garante acesso à bateria. Se o driver não fornecer a porcentagem, o app mostra **Bateria não informada**. Alguns receptores USB exigem integração específica.

## Dispositivos compatíveis

| Dispositivo | Conexão | Bateria | Carregamento |
| --- | --- | --- | --- |
| Bluetooth LE com Battery Service | Aparelho emparelhado no Windows | Leitura direta de `180F/2A19`; usa o menor valor válido quando há várias baterias expostas | Não inferido apenas pela porcentagem |
| HID Battery Strength | Relatório Feature com usage `0006:0020` | Valor do descritor convertido de seu intervalo lógico para porcentagem | Não inferido |
| Outros periféricos Bluetooth ou com bateria exposta pelo Windows | Dispositivo já conectado ou emparelhado no Windows | Porcentagem disponibilizada pelo driver; depende do modelo | Somente quando informado pelo Windows |
| Periféricos Bluetooth sem bateria disponível | Catálogo do Windows | Detectados com **Bateria não informada**, sem ícone individual na bandeja | Não inferido |
| Logitech G321 LIGHTSPEED | Receptor USB `046D:0B39` | Porcentagem informada pelo fone | Estimado após duas subidas consistentes da bateria; 100% vem da leitura do fone |
| DELUX M900 Pro | Receptor USB Xenta `1D57:FA60` / `1D57:FA65`, modelos de relatório `30` / `50` | Porcentagem confirmada em duas mensagens | Estado informado pelo mouse, inclusive na base; carga completa recebida separadamente |

O G321 e o receptor DELUX `1D57:FA65` foram lidos no hardware usado durante o desenvolvimento. Periféricos USB sem bateria disponível são filtrados, evitando teclados e outros aparelhos com fio na lista. Os novos leitores Bluetooth, HID e Redragon têm testes automatizados e referências de protocolo, mas **ainda precisam de validação nos periféricos correspondentes**. Não há garantia de suporte a todos os modelos ou à maioria numérica do catálogo de uma marca.

### Receptores Redragon implementados para teste

| Família | VID:PID | Exemplos nas referências | Seleção da interface |
| --- | --- | --- | --- |
| Areson | `25A7:FA07`, `25A7:FA08` | M913 antigo, M915RGB-WL | MI 1, comando `FF02:0002` Feature 17 e resposta `FF01:0000` Input 17; conexão confirmada antes da bateria; passos de 10% |
| Sinowealth | `258A:002F` | M690 Pro e receptores da família M602-KS | MI 1, `FF00:0001`, Feature 8, sem Input/Output; consulta conexão e bateria |
| Compx | `3554:F55D`, `3554:F5D5` | M916 Pro 1K e variantes M913 tri-mode/G49 | MI 1, `FF02:0002`, Input/Output 17; conexão, checksum e porcentagem validados |
| Evision | `320F:226F` | M999 | `FF1C:0092`, Input/Output 32; resposta precisa corresponder à sequência da consulta |

Esses IDs podem ser compartilhados por vários modelos. O app usa um nome de família quando o receptor não informa um nome de produto. Apenas o VID/PID não basta: as capacidades da interface também precisam corresponder. Não envia comandos proprietários a produtos desconhecidos. Não inclui o ID de cabo `3554:F55E` no leitor Compx desta versão, evitando tratar cabo e receptor como dois mouses.

**Fones Redragon:** esta versão tenta Windows, Bluetooth padrão e HID padrão. Não há leitor USB específico confirmado para Zeus Pro, Ire Pro ou todos os fones da marca. Se não houver leitura, abra **Compatibilidade e diagnóstico** e exporte o relatório para identificar o modelo e o próximo protocolo necessário.

A lista, o histórico e a personalização se adaptam aos aparelhos encontrados. A bandeja individual exibe apenas aparelhos com leitura ou estado de carga atual, além dos receptores sem fio integrados presentes. Se nenhum aparelho se qualificar, fica apenas o ícone principal do BateriaHub. Em **Personalizar > Dispositivos**, selecione um aparelho e use **Ocultar este dispositivo** para removê-lo do painel, da bandeja e dos avisos. Ele continua disponível nas configurações enquanto estiver no catálogo. Uma instalação nova não exibe G321 ou M900 fictícios.

O catálogo do Windows é consultado a cada 30 segundos, em segundo plano. A consulta de conexão precisa ser confirmada pelo Windows: apenas encontrar um aparelho emparelhado não o apresenta como conectado. Valores antigos ficam separados como última leitura. O driver pode manter um valor em cache mesmo conectado; o app não controla a frequência de atualização desse driver. Uma propriedade Bluetooth opcional usada como fallback não é um contrato público da Microsoft e pode não existir em algumas versões.

Bluetooth direto e HID/Redragon têm trabalhadores separados do catálogo Windows e dos leitores USB anteriores. Um provedor lento não congela o painel nem transforma valores antigos de outro provedor em bateria ao vivo. Interfaces do mesmo container são agrupadas. A leitura HID padrão usa apenas relatórios Feature de bateria; não lê teclas, movimento ou áudio.

## Instalar e usar

1. Abra a [página da versão](https://github.com/Anderson-C-Rodrigues/BateriaHub/releases/tag/v0.3.0).
2. Baixe `BateriaHub-v0.3.0-windows-x64.zip`. Os arquivos chamados **Source code** são o código, não o aplicativo pronto.
3. Extraia o ZIP para uma pasta sua, como Documentos. Não execute de dentro do ZIP.
4. Abra `BateriaHub.exe`. Ele começa na bandeja, perto do relógio; o ícone pode estar entre os ícones ocultos do Windows.
5. Conecte os receptores ou emparelhe os aparelhos nas configurações Bluetooth do Windows. Ligue ou acorde os dispositivos e clique em **Atualizar**.

Clique no ícone para ver as baterias. Use o botão direito para abrir o painel, personalizar, testar um aviso ou sair. Fechar ou minimizar o painel mantém o monitoramento ativo.

**Requisitos:** Windows 10 ou 11 de 64 bits e .NET Framework 4.8 ou posterior da família 4.x. O runtime não acompanha o ZIP. Não é necessário instalar Node, Python ou pacotes NuGet.

O executável desta versão não tem assinatura digital. Confira a origem do download e o arquivo `SHA256SUMS.txt` publicado junto do ZIP. Para calcular o hash:

```powershell
Get-FileHash .\BateriaHub-v0.3.0-windows-x64.zip -Algorithm SHA256
```

## O que dá para personalizar

- Nome, qualquer cor RGB e oito desenhos de ícone para cada aparelho.
- Ícone próprio em PNG, JPG ou ICO, com cópia mantida pelo app.
- Um ícone único de bateria ou um ícone separado para cada dispositivo na bandeja.
- Limite de bateria baixa entre 5% e 50%, aviso de 100%, som opcional e duração entre 4 e 20 segundos.
- Nove posições para os avisos, monitor fixo ou seguindo o mouse e tamanho entre 75% e 175%.
- Pausa dos avisos por uma hora, histórico dos últimos 50 avisos e exportação CSV.
- Histórico de bateria de até 24 horas e opção de reduzir animações.

As telas de personalização têm prévia. As escolhas só entram ao salvar; os botões de teste exibem avisos identificados como teste.

## Como interpretar a carga

**G321:** o protocolo consultado informa a porcentagem, mas não o cabo conectado. Por isso, `Carregando · estimado` pode demorar a aparecer ou mudar ao tirar o cabo. Uma queda da porcentagem ou cinco minutos sem subida cancelam a estimativa. O aviso de carga completa depende de uma leitura real de 100%.

**M900 Pro:** a porcentagem pode ficar congelada enquanto carrega. Nesse período o app mostra `Carregando` e separa a última porcentagem confiável. Quando o mouse transmite o estado de carga completa, mostra 100% e avisa.

Sem comunicação recente, o app deixa de apresentar o valor anterior como leitura ao vivo. Repouso, desligamento ou uso por Bluetooth podem causar esse estado.

## Dados e privacidade

Preferências, imagens, leituras e avisos ficam na pasta `data`, ao lado do executável. A versão distribuída começa sem dados de outra pessoa. O app não acessa microfone, não grava áudio, não abre servidor e não envia telemetria.

Não modifica DPI, botões, equalização, iluminação ou firmware. A inicialização com o Windows é opcional e pode ser desativada no próprio app. Leia o [guia de uso](LEIA-ME.md) antes de mover uma instalação com essa opção ativada.

## Compilar e testar

No Windows, com o repositório clonado:

```powershell
.\build.ps1
.\scripts\test.ps1
.\scripts\package-release.ps1
```

A compilação usa o compilador C# do .NET Framework instalado no Windows. O executável de desenvolvimento fica em `artifacts/build`; os pacotes ficam em `artifacts/releases`. A distribuição usa uma lista explícita de arquivos e não inclui `data`, diagnósticos ou cópias antigas.

A suíte atual tem **132 verificações automatizadas**, incluindo protocolos, avisos, personalização, persistência e geometria dos avisos. A CI não possui os periféricos: o funcionamento USB precisa continuar sendo validado em hardware real.

Veja [CONTRIBUTING.md](CONTRIBUTING.md) para estrutura, testes de hardware e inclusão de outros dispositivos.

## Licença e créditos

Disponível sob a [licença MIT](LICENSE). As referências dos protocolos e os avisos de marcas estão em [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

Projeto independente, sem afiliação com Logitech, DELUX ou Microsoft.
