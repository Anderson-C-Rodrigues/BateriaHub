# BateriaHub

**A bateria do seu fone e do seu mouse na bandeja do Windows.**

O BateriaHub acompanha o **Logitech G321 LIGHTSPEED** e o **DELUX M900 Pro** pelos receptores USB. Mostra as leituras em um painel ou resumo compacto e avisa quando é hora de recarregar ou quando a bateria chega a 100%.

Funciona localmente, sem conta, sem servidor e sem precisar manter o G HUB ou o software da DELUX abertos.

[Baixar para Windows](https://github.com/Anderson-C-Rodrigues/BateriaHub/releases/tag/v0.1.0) · [Guia de uso](LEIA-ME.md) · [English](README.en.md) · [Contribuir](CONTRIBUTING.md)

> Primeira versão pública. A compatibilidade foi validada em um PC com os dois modelos abaixo. O aplicativo ainda não é um monitor universal de periféricos.

## Dispositivos compatíveis

| Dispositivo | Conexão | Bateria | Carregamento |
| --- | --- | --- | --- |
| Logitech G321 LIGHTSPEED | Receptor USB `046D:0B39` | Porcentagem informada pelo fone | Estimado após duas subidas consistentes da bateria; 100% vem da leitura do fone |
| DELUX M900 Pro | Receptor USB Xenta `1D57:FA60` / `1D57:FA65`, modelos de relatório `30` / `50` | Porcentagem confirmada em duas mensagens | Estado informado pelo mouse, inclusive na base; carga completa recebida separadamente |

O G321 e o receptor DELUX `1D57:FA65` foram lidos no hardware usado durante o desenvolvimento. Outras revisões de receptor e firmware precisam de mais testes. **Bluetooth e outros modelos não estão implementados nesta versão.**

## Instalar e usar

1. Abra a [página da versão](https://github.com/Anderson-C-Rodrigues/BateriaHub/releases/tag/v0.1.0).
2. Baixe `BateriaHub-v0.1.0-windows-x64.zip`. Os arquivos chamados **Source code** são o código, não o aplicativo pronto.
3. Extraia o ZIP para uma pasta sua, como Documentos. Não execute de dentro do ZIP.
4. Abra `BateriaHub.exe`. Ele começa na bandeja, perto do relógio; o ícone pode estar entre os ícones ocultos do Windows.
5. Conecte os receptores, ligue o fone e mova o mouse para acordá-lo.

Clique no ícone para ver as baterias. Use o botão direito para abrir o painel, personalizar, testar um aviso ou sair. Fechar ou minimizar o painel mantém o monitoramento ativo.

**Requisitos:** Windows 10 ou 11 de 64 bits e .NET Framework 4.8 ou posterior da família 4.x. O runtime não acompanha o ZIP. Não é necessário instalar Node, Python ou pacotes NuGet.

O executável desta primeira versão não tem assinatura digital. Confira a origem do download e o arquivo `SHA256SUMS.txt` publicado junto do ZIP. Para calcular o hash:

```powershell
Get-FileHash .\BateriaHub-v0.1.0-windows-x64.zip -Algorithm SHA256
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

A suíte atual tem **76 verificações automatizadas**, incluindo protocolos, avisos, personalização, persistência e geometria dos avisos. A CI não possui os periféricos: o funcionamento USB precisa continuar sendo validado em hardware real.

Veja [CONTRIBUTING.md](CONTRIBUTING.md) para estrutura, testes de hardware e inclusão de outros dispositivos.

## Licença e créditos

Disponível sob a [licença MIT](LICENSE). As referências dos protocolos e os avisos de marcas estão em [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

Projeto independente, sem afiliação com Logitech, DELUX ou Microsoft.
