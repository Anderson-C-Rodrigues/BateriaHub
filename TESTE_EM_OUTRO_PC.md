# Testar no PC de outra pessoa

## Começar

1. Baixe o ZIP de Windows x64 na página da versão e extraia todos os arquivos para uma pasta sua.
2. Abra **BateriaHub.exe**. Ele começa na bandeja, perto do relógio. A seta de ícones ocultos do Windows pode conter o ícone.
3. Conecte os receptores do fone e do mouse. Ligue os aparelhos e mova o mouse para acordá-lo.
4. Clique no ícone e em **Atualizar**. Aguarde até um minuto para a primeira consulta.
5. Abra o painel para conferir porcentagem, origem da leitura e estado. O programa só cria ícone individual para aparelhos monitoráveis.

## O que esta versão consegue tentar

- Bateria já disponibilizada pelo Windows, incluindo Bluetooth clássico compatível.
- Serviço padrão **Battery Service** de Bluetooth LE, após o aparelho estar emparelhado no Windows. Não faz pareamento nem altera configurações Bluetooth.
- Campo padrão **HID Battery Strength** em relatórios Feature. Não lê teclas, movimento do mouse ou áudio para descobrir bateria.
- Receptores específicos das famílias Redragon **Areson**, **Sinowealth**, **Compx** e **Evision**. Os IDs e as capacidades da interface precisam corresponder à tabela do projeto; apenas o nome Redragon não basta.

Os novos leitores Redragon foram implementados com base em referências de protocolo e testes automatizados. Ainda precisam de validação no hardware desta instalação. Não há garantia de todos os modelos, nem estatística que comprove suporte à maioria do catálogo da marca.

## Se o fone ou mouse não aparecer

1. Abra **Testar compatibilidade.cmd**, ou **Compatibilidade e diagnóstico** no menu da bandeja.
2. Procure pelo nome do produto e pela coluna **Fabricante**. Alguns receptores usam nomes genéricos; a coluna **USB** mostra o VID:PID do modelo.
3. **Leitor implementado** significa que existe uma integração para aquela interface. Ela ainda precisa receber uma resposta válida. **Não identificado** significa que não existe leitor USB confirmado para aquele aparelho.
4. Clique em **Exportar diagnóstico** para salvar um arquivo JSON local. Ele contém modelos, VID/PID, leitores e capacidades, sem números de série, endereços Bluetooth ou caminhos de dispositivo. O app não envia o arquivo automaticamente.
5. Esse arquivo pode ser compartilhado com quem está desenvolvendo o app para identificar o modelo e planejar a próxima integração.

Se o modelo de fone oferecer Bluetooth, também é possível testá-lo emparelhado pelas configurações do Windows. A conexão Bluetooth e a conexão pelo receptor USB podem disponibilizar informações diferentes. Bluetooth não garante bateria em todos os fones.

Em caso de acesso bloqueado, feche temporariamente apenas o configurador oficial daquele periférico e atualize o BateriaHub. Não é necessário desativar proteções do Windows.

## Como comparar

Compare a leitura com o software oficial, quando existir. Teste o aparelho ligado, em repouso, carregando e após reconectar. Valores em passos de 10% são normais na família Areson; não são uma estimativa de autonomia. Alguns receptores armazenam a última porcentagem mesmo com o aparelho fora de alcance.

Um dispositivo listado apenas na tela de diagnóstico não ocupa a bandeja. Periféricos USB com fio sem bateria continuam fora do painel normal.
