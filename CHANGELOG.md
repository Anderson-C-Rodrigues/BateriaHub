# Changelog

## 0.3.0 — 2026-12-05

- Leitura direta do Battery Service em Bluetooth LE e do Battery Strength padrão em relatórios HID Feature.
- Leitores de bateria para famílias de receptores Redragon Areson, Sinowealth, Compx e Evision, com seleção estrita de IDs e capacidades.
- Confirmação de conexão quando disponível, checksums, sequência e validação de porcentagens; comandos desconhecidos não são enviados.
- Provedores independentes e agrupamento por container, sem renovar horários de leituras antigas ao atualizar outra fonte.
- Tela **Compatibilidade e diagnóstico**, exportação local sem serial/MAC/caminho, atalho e guia para testar em outro PC sem conhecer o modelo.
- 132 verificações automatizadas e manutenção do filtro contra periféricos com fio sem bateria.

Os novos leitores ainda precisam de validação nos periféricos correspondentes. Fones Redragon usam Windows/Bluetooth/HID padrão quando disponíveis; não há protocolo USB específico confirmado para todos os modelos. Não há garantia de cobertura da maioria do catálogo da marca.

## 0.2.1 — 2026-12-05

- Filtra periféricos USB sem bateria, evitando teclados e outros aparelhos com fio na lista.
- Ícones individuais da bandeja ficam restritos a leituras/estados de carga atuais e receptores sem fio com integração compatível.
- Remove ícones individuais ao desconectar e mantém o ícone principal quando nenhum aparelho se qualifica.
- Preserva preferências e o acompanhamento dos dispositivos sem fio compatíveis.
- 102 verificações automatizadas, incluindo regressões do filtro e da bandeja.

## 0.2.0 — 2026-12-03

- Detecção automática de outros periféricos pelo catálogo e pelas propriedades de dispositivos do Windows.
- Leitura de bateria genérica para aparelhos cujo driver disponibilize a porcentagem, incluindo Bluetooth compatível; conexão é confirmada separadamente.
- Estado **Bateria não informada** para aparelhos detectados sem porcentagem, sem inventar valores ou carregamento.
- Painel com quantidade variável de cartões e rolagem, histórico individual e resumo paginado na bandeja.
- Nome, cor, ícone, limites de aviso e ícones separados para aparelhos descobertos; opção de ocultar e reexibir.
- Identidade local estável por hash do container e preservação das preferências anteriores.
- Instalações novas não mostram aparelhos G321/M900 inexistentes.
- 93 verificações automatizadas; leitura USB do G321/M900 e descoberta de dois teclados conferidas no PC de desenvolvimento.

Limites: a leitura genérica depende do driver e pode usar valores em cache. O fallback Bluetooth é uma propriedade opcional, sem contrato público garantido. Não há consulta GATT direta ou protocolo universal de receptores USB. A leitura genérica ainda precisa de validação em periféricos Bluetooth reais. Executável sem assinatura digital.

## 0.1.0 — 2026-12-03

Primeira versão pública, em fase inicial de validação.

- Leitura de bateria do Logitech G321 LIGHTSPEED e do DELUX M900 Pro por receptores USB compatíveis.
- Monitoramento na bandeja, resumo compacto e painel com histórico local.
- Avisos de bateria baixa e carga completa, com proteção contra repetição.
- Indicação de carregamento informada pelo mouse e estimada para o G321.
- Personalização de nomes, cores e ícones, incluindo imagem própria.
- Ícones separados por aparelho, limites de aviso, som e duração configuráveis.
- Escolha de posição, monitor e tamanho dos avisos.
- Pausa dos avisos, histórico com exportação CSV e redução de animações.
- Compilação, testes e pacote de distribuição automatizados.

Limites: Bluetooth e outros periféricos não são suportados; revisões diferentes de firmware e receptor precisam de validação. O executável inicial não possui assinatura digital.
