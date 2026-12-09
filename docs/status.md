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

### Testes
- Domínio, integração (inclui regras de classificação, com Docker), bUnit dos componentes e configuração (`LaunchSettingsTests`).

### Manutenção
- 2026-11-28 — Dependências: FastEndpoints/Swagger 9.0.0, FluentValidation 12.2.0, EF Core/Design 10.0.15,
  MudBlazor 9.14.0, Blazor-ApexCharts 8.0.0, bUnit 2.15.2, FluentAssertions 8.11.0, Microsoft.NET.Test.Sdk 18.12.0,
  Testcontainers.PostgreSql 4.17.0, SSH.NET 2026.0.1, xunit.runner.visualstudio 4.0.1. Endpoints migrados para `Send.*Async`;
  validadores singleton.
- 2026-11-29 — `launchSettings.json` com perfil Development; correção do `legend` dos campos outlined no `app.css`.
- 2026-12-08 — Documentação reorganizada (`AGENTS.md` enxuto + `docs/`) e fluxo de subagentes com testes primeiro (D-022).
