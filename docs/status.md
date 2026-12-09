# Status do Projeto

> Leia ao escolher o próximo passo. Atualize ao concluir uma tarefa (D-011).

## Próximo passo

Nenhuma implementação funcional definida. Continuar pelas pendências de decisão ou por nova solicitação do usuário.

## Pendências de decisão

- Como tratar `TipoConta.CartaoCredito` na importação? (fatura vem em XLSX, relação 1:N com transações)
- Futuro: mover `DescricaoNormalizador` para um projeto `Financeiro.Domain` físico?
- Futuro: parser OFX (quando houver fonte que exporte nesse formato).

## Concluído

### Domínio e infraestrutura
- Entidades Conta, Categoria, Transacao, Tag, RegraClassificacaoAutomatica; value objects Dinheiro, Periodo; enums — com testes de domínio.
- `DescricaoNormalizador` em `Domain/Services` (D-014).
- EF Core + DbContext (complex property para `Dinheiro`).
- Infraestrutura de testes de integração (Testcontainers + WebApplicationFactory + PostgreSQL).

### API
- Contas: CRUD (Criar, Atualizar, Desativar, Listar, Obter).
- Transações: CRUD (Criar, Atualizar, Listar, Obter, Excluir — D-023) com filtros (dataInicio, dataFim, categoriaId, contexto, pessoa, tagId).
- Categorias: criar, atualizar, desativar e listar (com opção de incluir inativas).
- Tags: `POST /api/tags` com normalização, validação e 409 para duplicatas; endpoints de opções de categorias e tags.
- Fila de revisão: pendentes, classificar, desclassificar.
- Importação CSV Itaú — rejeita conta inativa e arquivo acima de 50 MiB.
- Regras automáticas: CRUD (`/api/regras-classificacao`), aplicação na criação/importação,
  sugestão por histórico (`/api/transacoes/{Id}/sugestao-classificacao`) — D-021.
- Relatórios: por conta (com total), composição por categoria, fluxo de caixa realizado (D-019), comparação por período e categoria.

### Frontend (Blazor + MudBlazor)
- Telas dos quatro relatórios, com filtros de período.
- Listagem analítica de transações com filtros e drill-down.
- Criação manual de transações; fila de revisão com classificação, desclassificação e criação de tags.
- Exclusão de transação com confirmação na listagem e na fila de revisão (D-023).
- Gestão de contas (criar, renomear, desativar) e de categorias.
- Importação CSV Itaú com seleção de conta ativa e tratamento de erro HTTP/validação.
- Navegação agrupada em Relatórios, Movimentações e Gestão.
- 2026-12-09 — Tela de regras de classificação (`/regras-classificacao`: criar, editar descrição, desativar, reativar) no grupo Gestão (D-021).
- 2026-12-09 — Fila de revisão busca a sugestão (regra automática ou histórico) ao abrir o painel e pré-preenche
  categoria/contexto/pessoa, com aviso da origem; nada é salvo sem confirmação (D-021).
- 2026-12-09 — Edição de transação (`/transacoes/{id}/editar`) a partir da listagem; categoria fica com a classificação.
- 2026-12-09 — Fila de revisão: painel de classificação virou folha lateral fixa à direita (diálogo com fundo
  escurecido; fecha com Esc — que antes fecha a lista de um select aberto — ou clique no fundo; foco preso no painel,
  volta ao "Classificar" da linha ao fechar ou ao título se a linha saiu da fila; linha selecionada destacada).
  Campo "Nova tag" deixou de ser obrigatório.
- 2026-12-09 — Tema MudBlazor com a paleta do app (`MainLayout`: primária verde `#1f5b43`, secundária neutra
  `#657068` — subtítulos deixaram de sair em rosa e o ativo do menu em roxo); link ativo do menu legível no fundo
  escuro; "Transações" só fica ativo na própria rota; toda página tem um único `<h1>` (visual h4), sem contorno do
  foco programático do `FocusOnNavigate`.
- 2026-12-09 — Classificação permite corrigir a natureza (D-024): `PUT /classificar` aceita `natureza` opcional;
  fila de revisão mostra a coluna Natureza e o painel tem o select Natureza pré-preenchido. Transferências e
  investimentos seguem na fila. Datas futuras são aceitas (D-025).
- 2026-12-09 — Rótulos pt-BR para enums na UI (`Components/Rotulos.cs`: "Conta corrente", "Transferência",
  "Cônjuge"…) em tabelas e selects (o valor enviado à API continua o nome do enum); na listagem de transações,
  valores de Transferência/Investimento ficam com cor neutra (D-001/D-003).
- 2026-12-09 — Filtros no celular (≤960px): campos da `.filter-strip` não crescem mais 150px de altura em coluna
  (Transações e relatórios); verificado no navegador (correção só de CSS, sem teste bUnit possível).
- 2026-12-09 — Composição abre com os últimos 30 dias (como Fluxo e Transações) e os quadros Receitas/Despesas
  ocupam a largura total em duas colunas (`.composicao-grid`). "Por conta" segue sem período padrão (saldo do
  período inteiro).
- 2026-12-09 — Categorias em ordem hierárquica: cada categoria raiz (alfabética, pt-BR) seguida das suas
  subcategorias, com recuo e traço (`.categoria-filha`); subcategorias sem o pai na lista vão ao final.

### Rodada de avaliação contínua (branch `melhoria/avaliacao-continua`)
- 2026-12-09 — Valor da transação fora de `numeric(18,2)` (mais de 2 casas, ex.: 0,001, ou acima de
  9.999.999.999.999.999,99) gerava HTTP 500 em criar/atualizar; agora 400 no campo `valor` (`RegrasValorTransacao`).
- 2026-12-09 — Importação devolvia `errors` com a mensagem trocada pelo nome do campo (`AddError` com sobrecarga
  errada); agora `{name: "arquivo"|"contaId", reason: <mensagem real>}`.
- 2026-12-09 — Mensagens de erro da API nas telas: helper único `Components/ErrosApi.cs` (entende `errors` em array
  do FastEndpoints, objeto, `detail`, `title`) substitui 6 cópias. Formato: "{padrão}. {mensagens}" ou
  "{padrão} (HTTP n)." — nunca o corpo bruto. Nova transação, classificar/excluir na Revisão e excluir em
  Transações passaram a mostrar a mensagem da API.
- 2026-12-09 — Período invertido (início > fim): Composição, Por conta e `GET /api/transacoes` devolviam zeros;
  agora 400 como Fluxo/Comparação. As telas avisam antes de chamar a API (`Components/Periodos.cs`, que também
  centraliza o período padrão de 30 dias).
- 2026-12-09 — Layout e acessibilidade: rota inexistente mostra "Página não encontrada" dentro do layout (404
  preservado; outros erros fora de `/api` mostram "Não foi possível abrir esta página" com o código; `/api` nunca
  recebe HTML); `<main id="conteudo">` com link "Pular para o conteúdo"; "Transações" fica ativo no menu na edição;
  foco de teclado visível (anel verde em botões/links; campos usam o sublinhado do MudBlazor).
- 2026-12-09 — D-026: descrição de um termo idêntica a uma classificada recebe sugestão por histórico (exceto
  PIX/TED/DOC/TRANSF/BOLETO). D-027: Transações paginada no cliente, 50 por página. D-028: importação aceita `.txt`.
- 2026-12-09 — Edição de transação: apagar o Valor não vira mais "0,01" nem emenda dígitos (sem `Min` no campo;
  valor ≤ 0 continua barrado no Salvar); conta inativa da transação aparece no select como "{Nome} (inativa)".
  Revisão: sugestão que chega depois só preenche categoria/contexto/pessoa ainda não tocados pelo usuário, e
  resposta de seleção anterior é descartada.
- 2026-12-09 — D-029: regra desativada pode ser reativada (`PUT /api/regras-classificacao/{Id}/reativar`; 400 se a
  categoria estiver inativa) com botão "Reativar" na tela. Regras: erro antigo some ao recarregar com sucesso.
  Revisão: sugestão que chega com o painel fechado é descartada. Paginador de Transações com aria-labels em
  português via `MudLocalizer` pt-BR (`Components/MudBlazorPtBr.cs`, só as 4 chaves do `MudTablePager` por ora).
- 2026-12-09 — Refatorações sem mudança visível: `Rotulos.DeNome<TEnum>` no lugar das lambdas `ToStringFunc`;
  `Periodos.TentarLerData` (só `yyyy-MM-dd`, cultura invariante) em Composição, Por conta e Transações; regra
  desativar/reativar no mesmo estado não altera `AtualizadaEm`; Desativar/Reativar da tela com método comum.
  Formulário de Nova/Editar transação não foi unificado: diferem em Data imediata, Observação, conta inativa e
  `ContaOpcao` próprios — custo maior que o ganho.
- 2026-12-09 — Nova transação: apagar o Valor ou digitar 0 não vira mais 0,01 ao sair do campo (sem `Min`); salvar
  com valor ≤ 0 mostra "O valor deve ser maior que zero.". Todas as telas leem datas com `Periodos.TentarLerData`.

### Pendências da revisão (2026-12-09, não bloqueantes)
- Período: checagem início > fim repetida em 4 endpoints; padrão `TentarLerData(...) || x is null` repetido em
  6 pontos de Comparação/Fluxo (cabe um `TentarLerDataObrigatoria`).
- Paginação de Transações: a paginação é no cliente (a API ainda devolve tudo do período).
- Valor: sem `CascadeMode.Stop`, um valor como -0,001 recebe duas mensagens (maior que zero + casas decimais).
- Regras: `aria-label` por linha na edição inline.
- Revisão: `MudAlert` pode renderizar `role="alert"` apesar de `role="status"`; `catch (Exception)` sem log; falta
  teste de exceção de rede.
- Edição de transação: carga só em `OnInitializedAsync`; formulário duplicado com `NovaTransacao.razor` (extrair
  `TransacaoForm`); sem cobertura de 500 na carga e duplo clique.
- Testes de componente: helpers de MudSelect/popover e `GatedHandler` repetidos entre classes (extrair base comum);
  `SpinWait.SpinUntil` bloqueante e `AguardarRenderAssentar` heurístico em `CorrecoesAvaliacaoBlazorTests`.
- Painel da revisão: linha selecionada sem `aria-current` (MudTable só oferece `RowClassFunc`); título da página é
  `<h4>` manual com classes do MudText (precisa de `@ref`/`tabindex`); teste de retorno de foco só garante que o
  alvo não é o painel; falta teste de "fechar e reabrir" em sequência.
- Tema: cores duplicadas em `MainLayout` (C#) e `app.css` (`--finance-*`); `Tertiary #bd654f` não serve para texto
  (3,97:1); secundária `#657068` sobre o fundo tem pouca folga (4,66:1); hover dos links do menu usa o mesmo fundo
  do ativo (diferença só pelo indicador).
- Natureza na classificação: sugestão não é recarregada ao trocar a natureza no painel (só ao reabrir); não há
  registro de que a natureza foi corrigida (auditoria); sem aviso de que a troca altera relatórios.
- Rótulos: `Rotulos.DeNome<TEnum>` despacha por `switch` fixo nos 4 enums; um enum novo cai no texto cru.
- Categorias: sem teste para ciclo (A↔B) e neto (A→B→C) na ordenação (hoje caem no final, sem perder linha);
  órfãs também recebem recuo; hierarquia só visual (a coluna "Categoria pai" informa leitores de tela);
  comparador pt-BR criado a cada carga.
- Relatórios: `DateTime.Today` usa o fuso do servidor.

### Testes
- Domínio, integração (inclui regras de classificação, com Docker), bUnit dos componentes e configuração (`LaunchSettingsTests`).

### Manutenção
- 2026-11-28 — Dependências: FastEndpoints/Swagger 9.0.0, FluentValidation 12.2.0, EF Core/Design 10.0.15,
  MudBlazor 9.14.0, Blazor-ApexCharts 8.0.0, bUnit 2.15.2, FluentAssertions 8.11.0, Microsoft.NET.Test.Sdk 18.12.0,
  Testcontainers.PostgreSql 4.17.0, SSH.NET 2026.0.1, xunit.runner.visualstudio 4.0.1. Endpoints migrados para `Send.*Async`;
  validadores singleton.
- 2026-11-29 — `launchSettings.json` com perfil Development; correção do `legend` dos campos outlined no `app.css`.
- 2026-12-08 — Documentação reorganizada (`AGENTS.md` enxuto + `docs/`) e fluxo de subagentes com testes primeiro (D-022).
