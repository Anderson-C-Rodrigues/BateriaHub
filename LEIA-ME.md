# BateriaHub

Aplicativo local para Windows com detecção automática de periféricos. Lê porcentagens de bateria disponibilizadas pelos drivers do Windows e mantém a leitura direta do Logitech G321 LIGHTSPEED e do DELUX M900 Pro pelo receptor USB. Abra **BateriaHub.exe** com dois cliques: ele inicia diretamente na bandeja, perto do relógio, sem abrir uma janela. Não precisa instalar bibliotecas, Node, Python, G HUB ou o programa da DELUX.

## Uso

- Periféricos USB sem bateria disponível ficam fora da lista. Na bandeja individual entram apenas aparelhos com leitura ou estado de carga atual, ou com receptor sem fio integrado presente. Bluetooth sem bateria pode aparecer no painel, mas não cria ícone individual. Se nenhum aparelho se qualificar, o ícone principal mantém o acesso ao app.

- Para outros modelos, conecte ou emparelhe o aparelho no Windows, ligue-o e clique em **Atualizar**. O catálogo é consultado automaticamente a cada 30 segundos. A lista é dinâmica e o resumo tem botões **Anterior** e **Próximos** quando há mais de dois aparelhos.
- **Bateria não informada** significa que o aparelho foi detectado, mas o Windows não forneceu uma porcentagem. Não há um comando USB universal para obter esse valor. **Conexão não confirmada** indica que a detecção não comprovou uma conexão atual; valores anteriores não são apresentados como bateria atual.
- Mantenha os receptores USB conectados e ligue os dispositivos. O mouse pode precisar de um movimento ou clique para sair do repouso.
- O G321 é consultado a cada 30 segundos. O mouse é acompanhado por suas transmissões automáticas; a porcentagem só aparece depois de duas leituras consecutivas iguais.
- Clique uma vez no ícone da bandeja para ver um resumo compacto. Clique com o botão direito para acessar o painel, atualizar, testar um aviso ou sair.
- Para abrir o painel diretamente, use **Abrir painel.cmd**. Executar o app de novo abre o resumo da instância existente; não cria outra instância de monitoramento.
- Para personalizar, use **Personalizar.cmd**, o botão **Personalizar** do painel ou **Personalizar e configurar** no menu da bandeja. O botão **Editar** de cada aparelho abre suas escolhas diretamente.
- O painel mostra a porcentagem real e o estado de carga. **Ver histórico** expande as leituras locais das últimas 24 horas. Não calcula autonomia estimada.
- O aviso de bateria baixa começa em 20%. Em **Personalizar > Avisos**, cada dispositivo pode ter um limite entre 5% e 50%. O aviso só rearma após a bateria superar o limite em cinco pontos. Os avisos aparecem no monitor onde está o mouse, sem roubar o foco, e podem ser dispensados pelo botão ×.
- **Carga completa (100%)** começa ativada e mostra um aviso na tela quando um dispositivo informa 100% ou quando o mouse transmite o estado de carga completa. Os avisos funcionam com o painel fechado e não roubam o foco. Para conferir a aparência, escolha **Testar notificação** no menu do ícone; o teste fica identificado e não altera os dados de bateria.
- O aviso de carga completa é emitido uma vez por ciclo e só rearma após uma leitura de 95% ou menos. O controle fica salvo ao reiniciar, evitando notificações repetidas ao reabrir o app. Uma oscilação de 100% para 99% e de volta não dispara outro aviso.
- Fechar, minimizar ou usar **Recolher** esconde o painel. O monitoramento continua. Para encerrar, use **Sair do BateriaHub** no menu do ícone.
- **Iniciar com o Windows** é opcional; a atualização preserva o que você já escolheu. Se ativar, mantenha o aplicativo nesta pasta; desmarque a opção antes de mover ou excluir o arquivo.

## Personalização

- O seletor lista os aparelhos detectados, inclusive os ocultos. Marque **Ocultar este dispositivo** para removê-lo do painel, da bandeja e dos avisos; desmarque para trazê-lo de volta. Reabra as configurações após conectar um aparelho novo para atualizar o seletor.
- Escolha um **nome** de até 32 caracteres, uma **cor RGB** pelo seletor ou código hexadecimal e um dos **oito ícones**: fone, mouse, teclado, controle, caixa de som, celular, bateria ou estrela.
- Você também pode escolher uma imagem **PNG, JPG ou ICO de até 5 MB e 4096 × 4096 pixels**. O app mantém uma cópia local e preserva a proporção e a transparência. O arquivo original pode ser movido depois.
- A prévia mostra a aparência antes de salvar. **Cancelar** descarta as mudanças de aparência; **Restaurar aparência** recupera o nome, a cor e o ícone originais daquele aparelho, preservando os ajustes de avisos.
- Os nomes e as cores aparecem no painel, no gráfico, no resumo, nos menus e nas notificações. Imagens e ícones escolhidos acompanham o aparelho no painel, no resumo, nos avisos e no modo de ícones separados.
- Cores muito escuras ficam salvas como você escolheu; a exibição recebe um ajuste de contraste para continuar legível. Imagens próprias mantêm suas cores originais.
- Em **Personalizar > Aplicativo**, ative **Um ícone de bandeja para cada dispositivo**. Cada ícone mostra o desenho e a cor escolhidos, um arco de bateria e a indicação de carga. Deixe desativado para usar o ícone único de bateria, na cor do aparelho com menor nível.
- As preferências ficam na pasta **data**. As atualizações preservam suas escolhas e uma cópia anterior de configuração é mantida para recuperação se o arquivo principal estiver danificado.

## Avisos e conforto

- Ative ou desative avisos de bateria baixa e de 100% por aparelho. As caixas do painel continuam sendo os controles gerais.
- Escolha a duração dos avisos entre **4 e 20 segundos** e ative um som opcional em **Personalizar > Avisos**.
- Em **Personalizar > Posição e tamanho**, escolha um dos **nove pontos da tela**, incluindo os cantos e o centro. Você pode seguir o monitor do mouse, usar o principal ou fixar um monitor específico.
- Ajuste o tamanho entre **75% e 175%**, ou use os botões **Pequeno**, **Padrão** e **Grande**. A prévia mostra a posição e as dimensões; **Testar posição e tamanho** mostra um aviso real identificado como teste antes de salvar.
- Os avisos respeitam a área útil da tela e a barra de tarefas. Se o monitor escolhido for desconectado, o aviso usa o principal. Em telas pequenas, o tamanho é reduzido para caber.
- Use **Pausar avisos por 1 hora** no menu da bandeja ou nas configurações para silenciar os avisos sem interromper o monitoramento. A mesma opção permite retomá-los antes do prazo. Se uma bateria ainda estiver no nível de aviso ao retomar, o app avalia a leitura atual.
- O **Histórico de avisos** guarda os 50 últimos avisos emitidos, incluindo testes identificados. Ele pode ser aberto pelo painel, pelo menu da bandeja ou nas configurações e exportado como CSV.
- A opção **Reduzir animações** simplifica os efeitos. As animações das janelas ficam paradas enquanto elas estão ocultas.

## Leitura e limites

O G321 é lido diretamente pelo receptor LIGHTSPEED, na interface HID FF00:0212. Seu protocolo de bateria não informa se o cabo está conectado. O aplicativo indica **Carregando · estimado** após duas subidas consistentes da bateria nas leituras ao vivo. A indicação pode levar alguns minutos para aparecer e não detecta imediatamente a retirada do cabo: uma queda da porcentagem ou cinco minutos sem subida cancelam a estimativa. Saltos grandes de calibração e intervalos sem comunicação não confirmam carga. Ao receber 100%, o aplicativo indica **Carga completa** e emite o aviso.

O DELUX M900 Pro é lido passivamente pelo receptor Xenta 1D57:FA60/FA65, com os modelos de relatório 30/50 e eventos 40/41. Nada é enviado ao mouse. O estado 3 indica **Carregando** (inclusive na base) e o estado 2 indica **Carga completa**. Ambos passam pela confirmação em duas mensagens consecutivas. Durante a carga, a porcentagem enviada pode ficar congelada; o app separa a última leitura conhecida e aguarda o sinal de carga completa em vez de mostrar uma progressão inventada. Em repouso, desligado ou sem uma leitura nova, a porcentagem anterior fica somente no histórico.

A leitura genérica usa as propriedades de bateria e conexão do Windows, leitura direta do serviço Battery Service de Bluetooth LE e o campo HID Battery Strength em relatórios Feature. Para Bluetooth LE, emparelhe primeiro pelo Windows. O app não faz pareamento e não lê teclas, movimento ou áudio. Quando há várias baterias expostas pelo serviço, usa o menor valor válido recebido. O driver ou receptor pode manter valores em cache; o fallback de propriedade Bluetooth do Windows é opcional e sem contrato público garantido pela Microsoft.

Há leitores de bateria para receptores específicos Redragon Areson, Sinowealth, Compx e Evision. São selecionados por VID/PID e capacidades de interface, sem experimentar comandos em outros modelos. Os novos leitores ainda precisam de validação no hardware correspondente. Para fones Redragon, os caminhos disponíveis são Windows, Bluetooth e HID padrão; não há protocolo USB específico implementado para todos os Zeus Pro/Ire Pro. Consulte **TESTE_EM_OUTRO_PC.md**.

Abra **Testar compatibilidade.cmd**, ou **Compatibilidade e diagnóstico** na bandeja, para identificar aparelhos e leitores. A lista de diagnóstico pode incluir aparelhos com fio sem alterar o painel ou os ícones. **Exportar diagnóstico** salva um JSON local com modelos, fabricantes, VID/PID e capacidades, sem serial, endereço Bluetooth ou caminho de dispositivo. O app não envia o arquivo automaticamente.

Não altera DPI, botões, áudio, iluminação nem firmware. Não acessa microfone, não abre portas de rede e não envia dados para a internet. Preferências e histórico ficam na subpasta **data**. Não precisa de administrador em condições normais; se outro programa bloquear o receptor, o painel informa o erro e tenta reconectar.

## Desenvolvimento e verificação

Código C# para .NET Framework 4.8, compilado com o compilador incluído no Windows. No código-fonte do repositório:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\scripts\test.ps1
.\scripts\package-release.ps1
& .\artifacts\build\BateriaHub.exe --probe
& .\artifacts\build\BateriaHub.exe --panel
& .\artifacts\build\BateriaHub.exe --notification-test
& .\artifacts\build\BateriaHub.exe --settings
& .\artifacts\build\BateriaHub.exe --compatibility
& .\artifacts\build\BateriaHub.exe --diagnostic
& .\artifacts\build\BateriaHub.exe --exit
```

O teste grava **test-results.txt** ao lado do executável compilado. O diagnóstico aguarda 12 segundos e grava **diagnostico.json**, com leituras, horário e capacidades das interfaces, sem números de série ou endereços dos dispositivos; ele não modifica o histórico. Evite executá-lo com o monitoramento aberto para não fazer duas consultas simultâneas. As opções `--panel`, `--notification-test`, `--settings` e `--exit` enviam o pedido à instância existente. O modo padrão e `--tray` iniciam sem janela. O ZIP de distribuição não inclui ferramentas de compilação nem dados de outra instalação.

O código dos decodificadores e da interface é próprio. Os fatos dos protocolos e as referências estão em **THIRD_PARTY_NOTICES.md**. Aplicativo independente, sem afiliação com Logitech, DELUX, Redragon ou Microsoft.
