# Responsividade e uso no celular — planejamento

**Data:** 30/11/2026. **Estado:** planejamento; nenhuma alteração de código aplicada. Diagnóstico feito sobre o código atual; a auditoria visual em aparelho/emulação é a primeira etapa da execução.

## Objetivo

Permitir que as pessoas usem a aplicação pelo celular com a mesma completude do desktop: entrar, escolher a horta, navegar entre áreas, consultar listas e detalhes, registrar e corrigir fatos em campo e acompanhar indicadores. O desktop continua prioritário para a gestão, conforme a direção de 06/11/2026; o celular precisa ser completo, não uma versão reduzida.

Fontes: [arquitetura do frontend](../../../.codex/arquitetura-frontend.mdc) (seção 7), [contexto de UI](../../../.claude/skills/ui-ux-pro-max/references/horta-context.md) e [reestruturação visual](Reestruturacao_Visual_Horta.md), que já fixou as faixas de 320/390/768/1280/1920 px para as telas de organização.

## Situação atual

Já existe uma base responsiva que este plano deve **preservar e estender**, não substituir:

| Área | O que já funciona |
| --- | --- |
| Estrutura | `index.html` com `viewport` e `theme-color`; `AppShell` com menu lateral a partir de `lg` e menu em `<dialog>` com botão no cabeçalho abaixo disso; `min-h-dvh`/`h-dvh` |
| Controles | Botões, campos e selects com `min-h-11` (44 px) e `touch-manipulation`; `::picker(select)` limitado à largura da tela |
| Listas | `.data-table` vira lista rotulada (`data-label`) abaixo de 640 px; `.table-scroll` para rolagem interna; `.org-row` quebra linha |
| Formulários | `.form-section-fields` em uma coluna e duas a partir de `sm`; `.editor-actions` fixa no rodapé do formulário; filtros recolhíveis (`.filter-toggle`) |
| Detalhes | `.detail-facts` em coluna única; abas (`.record-tabs-list`) com rolagem horizontal |
| Panorama | `.garden-scene` com `touch-action: none` e altura própria no celular |

## Lacunas identificadas no código

1. **Zoom automático no iOS.** Campos usam `text-sm` (14 px). O Safari do iPhone amplia a página ao focar campos com fonte menor que 16 px, desalinhando a tela durante o registro. Corrigir com `text-base sm:text-sm` em `input, select, textarea` (styles.css, linha 33).
2. **Teclado virtual e ações fixas.** `.editor-actions` é `sticky bottom-0`; com o teclado aberto pode cobrir o campo focado ou mensagens de erro. Conferir com `dvh`/`scroll-margin-bottom` e, se necessário, deixar a barra estática abaixo de `sm`.
3. **DataGrid (lista de hortas).** O componente Metronic é tabela larga com redimensionamento de colunas; no celular depende de rolagem horizontal. Definir apresentação em lista/cartão compacto abaixo de `sm`, reaproveitando o padrão de `.data-table`.
4. **Tabelas fora do padrão.** `ConsumptionPanel` (irrigação) usa `<table>` próprio; conferir se usa `.data-table` com `data-label` ou se transborda.
5. **Histórico/auditoria.** `AuditHistory` e `HistoryPanel` mostram antes/depois em duas colunas a partir de `md`; conferir valores longos (UUIDs, textos) sem quebra.
6. **Cabeçalho.** Seletor de horta, botão de menu e conta dividem 320 px; nomes longos de horta precisam truncar com nome completo acessível.
7. **Diálogos e popovers.** `interactive-modal-backdrop` e `interactive-properties-popover` usam `100vh`; trocar por `dvh` para não esconder ações atrás da barra do navegador.
8. **Editor interativo do mapa (`InteractiveGardenPage`, ~1600 linhas).** Praticamente sem ajustes por faixa de largura; desenho com ponteiro de precisão, painel posicionado por coordenadas e menu de canteiro com largura fixa no desktop. **Fora do escopo padrão:** alterações no cadastro interativo exigem pedido específico (ver decisões abaixo).
9. **Indicadores e visão geral.** Grupos e cartões de indicadores precisam ser conferidos em 320 px: unidades, cobertura e estado (NoData/Partial) não podem ser cortados.

## Decisões a tomar pelo responsável

| Decisão | Opções | Recomendação |
| --- | --- | --- |
| Editor do mapa no celular | **Decidido em 30/11/2026: mapa interativo configurado apenas no computador; criação e gestão da horta (dados, setores, canteiros e registros) também pelo celular, pelas telas tradicionais** | — |
| Instalação como app (PWA) | Manifesto e ícone para "Adicionar à tela inicial", sem modo offline | Manifesto simples; offline não, pois o registro depende da API e da idempotência do servidor |
| Navegação inferior | Manter menu em diálogo ou acrescentar barra inferior com atalhos | Manter o diálogo; avaliar barra inferior só se a auditoria mostrar uso frequente de 3–4 áreas em campo |
| Aparelhos de referência | Larguras-alvo e navegadores | 320, 360, 390, 768 px; Chrome Android e Safari iOS |

## Etapas

| Etapa | Escopo | Saída |
| --- | --- | --- |
| 0. Auditoria | Percorrer todas as áreas em 320/390/768 px (emulação + um aparelho real) com dados demonstrativos já existentes; anotar transbordamentos, cortes, alvos pequenos e problemas de teclado | Lista priorizada de telas, com capturas fora do repositório |
| 1. Base global | Fonte dos campos (iOS), `dvh` em diálogos/popovers, ações fixas vs. teclado, cabeçalho em 320 px, quebra de textos longos (`overflow-wrap: anywhere`) | Ajustes em `styles.css`, `AppShell` e componentes compartilhados |
| 2. Listas e tabelas | DataGrid de hortas em lista no celular; `ConsumptionPanel` e demais tabelas no padrão `.data-table`; paginação e filtros utilizáveis com o polegar | Todas as listagens sem rolagem horizontal da página |
| 3. Fluxos de campo | Prioridade por uso em campo: irrigação, coletas ambientais, plantio/avaliação, colheita, atividades, ocorrências. Formulário, correção com motivo, invalidação, conflito 409 e histórico | Registro completo em 390 px sem zoom nem rolagem horizontal |
| 4. Consulta e gestão | Visão geral/indicadores, catálogos, custos, usuários, conta, detalhes e históricos | Consulta legível em 320 px |
| 5. Mapa e panorama | Conforme a decisão acima: aviso de somente consulta no editor ou plano próprio de edição por toque; panorama apenas conferido (sem alterar câmera, assets ou geometria) | Comportamento definido e documentado |
| 6. Instalação (opcional) | Manifesto, ícones e `apple-touch-icon` | Aplicação adicionável à tela inicial |

Cada etapa é uma entrega própria (commit/PR), para revisão incremental.

## Andamento

**30/11/2026 — etapas 0 e 1 (parcial).**

- Auditoria: feita apenas na tela de entrada (320 e 1280 px), que não exige API. As demais telas exigem login e a API, que em Development tem `ApplyMigrationsOnStartup=true` e, por isso, não foi iniciada nesta sessão. A auditoria autenticada fica pendente: com a API em execução e a sessão aberta pelo responsável no navegador.
- Aplicado em `styles.css`: campos, `select-inline` e seletor de horta com fonte de 16 px abaixo de 640 px (14 px a partir de `sm`), contra o zoom automático do iOS; `break-words` no conteúdo principal e `70dvh` na altura mínima; `scroll-margin-bottom` nos campos e alertas de `.editor-panel`, para não ficarem sob a barra fixa de ações com o teclado aberto; popover de propriedades do mapa limitado por `dvh` (somente CSS, sem alterar comportamento do editor).
- Cabeçalho em 320 px: sem ajuste necessário no código — o seletor de horta fica no menu quando há várias hortas e a conta mostra só o avatar abaixo de `sm`. Conferir na auditoria autenticada.
- Verificado: `npm run build` e `npm run lint` aprovados (o aviso de lint em `GardenDataGrid.tsx` já existia). Na tela de entrada em 320 px: campos com 16 px e 44 px de altura, botões com 44 px, sem rolagem horizontal; em 1280 px os campos voltam a 14 px. Não verificado: telas autenticadas, teclado virtual em aparelho real e Safari iOS.

**30/11/2026 — etapas 2 a 4 (pelo código).** Por decisão do responsável, a implementação segue sem conferência visual a cada etapa; a validação completa fica para o final.

- Etapa 2: a lista de hortas (DataGrid) ocupa a largura da tela abaixo de 640 px (nome flexível, situação com 7 rem), sem as larguras fixas de 660 px; botões da paginação do DataGrid com 32 px no mouse e 44 px em toque, e seletor de itens por página com 44 px em toque. A tabela de consumo da irrigação já usava o padrão `.data-table` com rótulos e não foi alterada.
- Alvos de toque: em telas de toque (`pointer: coarse`), itens do menu da conta, navegação, abas de registro, botões segmentados, links compactos da organização, ações de ciclo/canteiro e botões das mensagens passam a 44 px; o botão de ajuda (?) mantém o desenho e ganha área de toque maior. Editor do mapa e panorama ficaram fora.
- Etapa 3: campos de data/hora com alinhamento e largura corretos no Safari do iPhone; espaço à direita dos campos com unidade ampliado para unidades longas (R$/m³, L/min). Os formulários já tinham `inputMode` decimal/numérico, uma coluna no celular e ações em largura total.
- Etapa 4 e navegação: abaixo de 1024 px, o cabeçalho (menu e conta) fica fixo no topo durante a rolagem, com `scroll-padding` para que foco e âncoras não fiquem sob ele. Detalhes, histórico, indicadores e jornada já tinham grade em coluna única e quebra de texto; nenhuma alteração adicional identificada pelo código.
- Verificado: `npm run build` e `npm run lint` aprovados (mesmo aviso preexistente). Não verificado visualmente.

**Pendente:**

- Validação final completa (API em execução sem migrations automáticas e sessão aberta pelo responsável): todas as áreas em 320/390/768/1280/1920 px, teclado, zoom de 200% e um aparelho real Android e iOS.
- Etapa 6 (instalação como app) aguarda decisão.
- ~~Terreno em horta nova~~: decidido em 30/11/2026 — no celular, setores e canteiros ficam liberados mesmo sem terreno (ver abaixo).

**30/11/2026 — etapa 5.** `horta/mapa` em tela estreita (abaixo de 768 px, ou de toque com altura até 500 px) mostra `MobileMapNotice`: aviso de que o editor está disponível em tablet/computador e acessos à visão panorâmica, Setores e Canteiros. A condição é avaliada ao abrir a página, para que girar o aparelho não desmonte um editor aberto. A panorâmica e o editor no desktop não foram alterados. Build e lint aprovados; sem conferência visual.

## Padrões a aplicar

- Mobile-first com utilitários Tailwind nos componentes; tokens `horta-*` e classes de `@layer` já existentes. Nenhum kit visual novo.
- Faixas: abaixo de 640 px uma coluna, margens de 16 px e menu em diálogo; 640–1023 px duas colunas em formulários; a partir de 1024 px menu lateral.
- Uma ação principal por tela, visível sem rolar até o fim em formulários longos; ações destrutivas separadas da principal.
- Alvos de 44 px e espaçamento mínimo de 8 px entre ações; foco visível; nenhuma informação dependente só de cor ou de hover.
- Teclado numérico adequado (`inputMode="decimal"`/`numeric`) nos campos de medida, mantendo a conversão pt-BR e a distinção vazio/zero.
- Tabelas: lista rotulada no celular; rolagem interna apenas quando a comparação lado a lado for essencial, com indicação visível.
- Respeitar `prefers-reduced-motion` e zoom de 200%.

## Critérios de aceite

1. Todas as áreas funcionam em 320, 390 e 768 px, além de 1280/1920 px, sem rolagem horizontal da página.
2. Registrar, corrigir, invalidar e consultar histórico de irrigação e dos demais fatos é possível em 390 px, com teclado virtual aberto, sem zoom involuntário e sem ações cobertas.
3. Menu, seletor de horta e conta acessíveis com uma mão; Escape e restauração de foco preservados.
4. Listas paginadas e filtros reais da API continuam iguais; nenhuma ordenação/filtro local substitui a API.
5. Desktop sem regressão visual nas telas alteradas.
6. Editor do mapa e panorama tratados conforme a decisão registrada, sem alteração não autorizada.

## Verificação

Por etapa: `npm run build` e `npm run lint` em `hortacomunitaria-webapp/`, conferência em emulação nas larguras-alvo e teclado. Uma rodada final em aparelho real (Android e iOS). Integração/E2E com API e banco seguem dispensadas nesta fase; nenhuma escrita no banco, seed ou migration para obter capturas.

**30/11/2026 — terreno no celular.** Decisão do responsável: em telas sem o editor do mapa, cadastrar setores e canteiros não exige terreno desenhado. `useMapEditorAvailable` (`src/hooks/`) centraliza a condição de tela usada pelo mapa, pelo `TerrainGate` e pelos cadeados do menu. No celular, o `TerrainGate` não bloqueia e mostra apenas o aviso de que o terreno pode ser desenhado depois, em computador ou tablet; no desktop, o bloqueio de horta nova continua como antes. O servidor já não exigia terreno para esses cadastros. Build e lint aprovados; sem conferência visual.

**30/11/2026 — validação no navegador.** Feita com API e front locais, com uma conta Adm de teste fictícia criada pelo comando explícito `--seed-test-admins`, sem migrations ou seed de negócio e sem salvar formulários. As 37 rotas (visão geral e 10 indicadores, horta, irrigação, ambiente, cultivo, produção, atividades, participantes, ocorrências, custos, catálogo, hortas, usuários e conta) foram percorridas em 320, 390, 640×400 (equivale a 1280×800 com zoom de 200%), 768 e 1280 px, sem rolagem horizontal da página. Conferidos visualmente em 390 px: visão geral, lista de canteiros, lista e formulário de irrigação (campos com 16 px e barra de ações fixa) e menu lateral, que fecha com Esc e devolve o foco ao botão. Em 768 px, o editor do mapa abre normalmente. O foco por teclado fica visível no desktop. Correções: o cartão do conteúdo não ocupava a largura total abaixo de 640 px (`-mx-4` com `w-full`); na visão geral, em telas sem o editor, o atalho "Editar desenho" fica oculto, o percurso não bloqueia setores e canteiros e o cartão do mapa indica que o desenho é feito no computador ou tablet. Pendentes: 1920 px, aparelhos reais Android e iOS (zoom de campos e seletores de data nativos) e celular deitado.
