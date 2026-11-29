# AGENTS.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Financeiro Pessoal** — a personal finance system built as a .NET 10 WebAPI with FastEndpoints (backend) and Blazor Server + MudBlazor (frontend). It uses a vertical-slice + REPR architecture with EF Core + PostgreSQL for persistence. The project is a single-solution monorepo with two projects: `src/Financeiro.Api` (API + domain + components) and `tests/Financeiro.Tests` (test suite).

The system controls income, expenses, transfers, and investments across multiple independent classification axes: **Natureza** (Receita/Despesa/Transferencia/Investimento), **Categoria** (hierarchical), **Contexto** (Pessoal/Familiar/YouTube/Blog/Site/Investimentos/Outro), **Pessoa** (Eu/Conjuge/Filho/Outro), and **Tags** (free-form, multiple per transaction).

## Primary Source of Truth

**`CONTEXT.md`** — read this file entirely before any work. It defines the domain model, rules (D-001 onwards), invariants, and the execution workflow. The system uses an "anti-hallucination mechanism": `CONTEXT.md` is the authority; if any AI output contradicts it, the file wins. The current status and next steps are tracked at the bottom of `CONTEXT.md` — check it before starting work.

## Commands

```bash
# Build
dotnet build

# Run all tests
dotnet test

# Run a single test class
dotnet test --filter "FullyQualifiedName~TransacaoTests"

# Run a single test method
dotnet test --filter "FullyQualifiedName~TransacaoTests.Transferencia_EhNeutra_NaoAfetaFluxoDeCaixa"

# Watch mode for development (API)
dotnet watch run --project src/Financeiro.Api
```

No lint command is configured; `TreatWarningsAsErrors` is `false` in the API project.

## Local Configuration & HTTPS

### Connection String (user-secrets)

A connection string **não** fica no `appsettings.json` — foi removida para não versionar a senha. Ela vive em `dotnet user-secrets`, vinculada ao `UserSecretsId` declarado em `Financeiro.Api.csproj`.

```bash
# Configurar (uma vez, dev local)
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=financeiro;Username=financeiro;Password=financeiro" --project src/Financeiro.Api

# Listar
dotnet user-secrets list --project src/Financeiro.Api
```

- **Dev local:** `dotnet run` e `dotnet watch` leem os secrets automaticamente.
- **Testes de integração:** não dependem disso — `PostgresFixture` injeta a connection string do Testcontainer via `WebApplicationFactory`.
- **CI / produção:** usar variável de ambiente `ConnectionStrings__Postgres` (duplo underscore substitui os dois-pontos).
- **Sem connection string configurada:** `Program.cs` lança `InvalidOperationException("Connection string 'Postgres' não configurada.")` no startup — falha rápida e explícita.

### HTTPS / TLS termination

A API **não** usa `app.UseHttpsRedirection()` nem `app.UseHsts()`. O TLS é terminado por um **proxy reverso externo** (com o certificado), que fala HTTP com a API na rede interna.

- **Dev local:** `dotnet run` serve HTTP puro — sem redirect.
- **Perfil de execução:** `src/Financeiro.Api/Properties/launchSettings.json` define `Development` para o perfil padrão do projeto; `dotnet run --no-launch-profile` ignora esse perfil e usa o ambiente informado no processo (Production, se não configurado).
- **Testes de integração:** `WebApplicationFactory` usa HTTP; a ausência de redirect evita 307 inesperados.
- **Produção:** o proxy (ex.: nginx, Caddy, Traefik) é responsável por TLS e por redirecionar HTTP→HTTPS externamente.
- **Consequência:** se um dia a API for exposta diretamente (sem proxy), será preciso reintroduzir `UseHttpsRedirection()` e `UseHsts()` — idealmente condicionados a `!app.Environment.IsDevelopment()`.

## Architecture

### Single-Project Domain

Despite the stack table in `CONTEXT.md` showing separate layers, the actual implementation is a **single project** (`Financeiro.Api`). Domain entities, value objects, enums, services, features, infrastructure, and Blazor components all live under `src/Financeiro.Api/`. Namespaces provide organization:

- `Financeiro.Domain.Entities` — Conta, Categoria, Transacao, Tag, RegraClassificacaoAutomatica
- `Financeiro.Domain.Enums` — NaturezaTransacao, TipoConta, Pessoa, Contexto
- `Financeiro.Domain.ValueObjects` — Dinheiro, Periodo
- `Financeiro.Domain.Services` — DescricaoNormalizador (text normalization, used by Transacao)
- `Financeiro.Features.<NomeDaFeature>` — vertical slices (one folder per use case)
- `Financeiro.Infrastructure.Persistence` — EF Core DbContext + migrations
- `Financeiro.Infrastructure.Importers` — CSV/OFX import (CSV Itaú done; OFX pending)
- `Financeiro.Api.Components` — Blazor Server + MudBlazor UI (pages and shared layout)

### Key Design Decisions

- **Entities are `sealed`.** All entity classes use the `sealed` modifier.
- **No balance on entities.** `Conta.Saldo` is a calculation, not a stored property.
- **`Dinheiro`** is always stored as `decimal` (never `double`/`float`) and is always the absolute value. The sign comes from `NaturezaTransacao` and the `SinalFluxo()` method.
- **Transferencia and Investimento are neutral** — they don't affect cash flow (`EhNeutra()` returns true, `SinalFluxo()` returns 0).
- **Contexto and Pessoa are enums in the MVP**, not database tables. Migration to lookup tables is planned for later.
- **Conta ≠ Contexto.** Account is "where the money is"; Context is "for what purpose."
- **Aporte/Resgate of investments = neutral transfer** in the MVP.
- **Private setters** on all entities — changes happen only via behavior methods (e.g., `Classificar`, `Desclassificar`, `AdicionarTag`, `NormalizarDescricao`).
- **EF Core constructors are private**; EF Core uses them for materialization while domain creation uses public constructors.
- **Normalization is a domain concern.** `DescricaoNormalizador` lives in `Financeiro.Domain.Services` and is invoked by `Transacao`'s constructor and `Atualizar` method — never by endpoints.
- **`TransacaoResponse` is shared.** All transaction endpoints use the same response record (defined in `Features/Transacoes/TransacaoResponse.cs`), eliminating duplication.
- **`Desclassificar` clears tags.** When a transaction is unclassified, its tags are removed along with its category.
- **Reclassification is allowed.** Calling `Classificar` on an already-classified transaction overwrites the previous classification silently.
- **Classificar returns 404 for missing tags.** If any `TagId` in the request does not exist, the endpoint returns 404 instead of ignoring it.
- **Automatic classification:** rules are stored in `regras_classificacao_automatica`, ordered by descending priority; matching observes normalized term boundaries. Historical matches suggest a classification but never auto-apply it.
- **Neutral nature guard:** Transferência and Investimento are excluded from automatic rules and historical suggestions.

### Transaction Flow

The data ingestion pipeline is partially implemented:

1. ✅ Import CSV Itaú ✅; OFX ⏳
2. ✅ Normalize (applied automatically by `Transacao` constructor and `Atualizar`)
3. ✅ Apply prioritized automatic rules on manual creation and CSV import
4. ✅ Suggest by automatic rule first, then normalized-description history
5. ✅ Review queue (`/api/transacoes/pendentes`, `/classificar`, `/desclassificar`)
6. ⏳ Final classification (manual endpoint exists; suggestions are user-reviewed)

### Testing Strategy

- **Domain tests** live in `tests/Financeiro.Tests/Domain/` and use xUnit + FluentAssertions (no external dependencies).
- **Integration tests** use Testcontainers + WebApplicationFactory against a real PostgreSQL instance, via a shared `PostgresFixture` and `IntegrationTestBase`. Each test class inherits from `IntegrationTestBase` and calls `ClearDatabaseAsync()` in the Arrange phase.
- **Component tests** with Bunit will be added when Blazor components exist.
- Tests follow the naming convention `MetodoCenarioResultadoEsperado` (e.g., `Transferencia_EhNeutra_NaoAfetaFluxoDeCaixa`) and the explicit Arrange/Act/Assert pattern.

## Current State

- **Atualização de dependências (2026-11-28):** FastEndpoints/FastEndpoints.Swagger 9.0.0, FluentValidation 12.2.0, EF Core e Design 10.0.15, MudBlazor 9.14.0, Blazor-ApexCharts 8.0.0; testes: bUnit 2.15.2, FluentAssertions 8.11.0, Microsoft.NET.Test.Sdk 18.12.0, Testcontainers.PostgreSql 4.17.0, SSH.NET 2026.0.1 e xunit.runner.visualstudio 4.0.1. Endpoints usam `Send.*Async`; validadores são singleton por exigência do FastEndpoints 9. `dotnet build` passou sem avisos.
- **Correção visual global (2026-11-29):** `app.css` oculta o texto do `legend` dos campos outlined do MudBlazor sem remover o fieldset nem sua notch; a URL versionada da folha invalida o CSS em cache. O fieldset `.tag-picker` permanece inalterado.
- ✅ Entities: Conta, Categoria, Transacao, Tag, RegraClassificacaoAutomatica (existing entities have domain tests)
- ✅ Value objects: Dinheiro, Periodo (with tests)
- ✅ Enums: NaturezaTransacao, Contexto, Pessoa, TipoConta (with tests)
- ✅ Domain services: DescricaoNormalizador in `Domain/Services/` (D-014, with tests)
- ✅ Project structure confirmed (2 projects, namespaces within Financeiro.Api)
- ✅ EF Core DbContext configuration (complete with complex property for Dinheiro)
- ✅ Features/endpoints: Contas CRUD (Criar, Atualizar, Desativar, Listar, Obter)
- ✅ Features/endpoints: Transações CRUD (Criar, Atualizar, Listar, Obter)
- ✅ Integration tests infrastructure (Testcontainers + WebApplicationFactory + PostgreSQL)
- ✅ Integration tests: Contas (5 test classes, covering all CRUD operations)
- ✅ Integration tests: Transações (5 test classes, covering all CRUD operations)
- ✅ Importação CSV Itaú
- ✅ Review queue: `GET /api/transacoes/pendentes`, `PUT /api/transacoes/{Id}/classificar`, `PUT /api/transacoes/{Id}/desclassificar` + `FilaRevisaoTests`
- ✅ Shared `TransacaoResponse` (eliminated 7 duplicated response records)
- ✅ Blazor Server + MudBlazor frontend: relatórios, listagem/criação/revisão de transações, gestão de contas e importação CSV Itaú
- ✅ Filtros na listagem de transações (período, categoria, contexto, pessoa, tagId)
- ✅ Relatório por conta (com total no final)
- ✅ Composição por categoria (GET /api/relatorios/composicao)
- ✅ Fluxo de caixa realizado (GET /api/relatorios/fluxo-caixa) — sem projeção (D-019)
- ✅ Comparação por período e categoria (GET /api/relatorios/comparacao)
- ✅ Frontend Blazor + MudBlazor para relatórios por conta, composição, fluxo realizado e comparação
- ✅ Testes Bunit dos componentes de relatório
- ✅ Listagem analítica de transações com filtros de período, categoria, contexto, pessoa e tag
- ✅ Drill-down para detalhes da transação selecionada
- ✅ Endpoints de opções para categorias e tags
- ✅ Tela de criação manual de transações
- ✅ Tela da fila de revisão com classificação e desclassificação
- ✅ Criação de tags diretamente na fila de revisão, com seleção imediata e proteção contra duplicidade
- ✅ Tela de gestão de contas (cadastro, renomeação e desativação)
- ✅ Tela de importação CSV Itaú com seleção de conta ativa e tratamento de erro HTTP/validação
- ✅ API de importação rejeita contas inativas e arquivos acima de 50 MiB
- ✅ Navegação agrupada em Relatórios, Movimentações e Gestão
- ✅ Navegação Blazor para criação, revisão, importação e gestão de contas
- ✅ 10 testes Bunit de contas/importação e testes de integração para os limites da importação
- ✅ Test suite: 222 testes passando (incluindo testes Bunit e integrações)
- Fase 1 do dashboard (endpoints de relatório) completa.
- Fase 2 do dashboard (telas Blazor dos relatórios) completa.
- Fase de filtros e drill-down da listagem de transações completa.
- ✅ Automatic classification rules persisted with CRUD, priority and safe normalized-term matching
- ✅ Rule application during manual transaction creation and CSV import; history only provides pending-transaction suggestions
- ✅ 10 testes de domínio de correspondência, similaridade e validação de regras passaram
- ✅ Testes de integração para regras, prioridade, sugestão por histórico, neutralidade e desativação executados em `tests/Financeiro.Tests/Features/RegrasClassificacao/RegrasClassificacaoTests.cs` com Docker/Testcontainers
- Próximo passo por CONTEXT.md: nenhuma implementação funcional adicional definida neste status; continuar pelas pendências de decisão ou por uma nova solicitação.

**Next step per CONTEXT.md:** execute rule integration coverage and the full suite after Docker/Testcontainers becomes available.

## Conventions

- `DateOnly` for transaction dates; `DateTime` (UTC) for audit timestamps.
- `Guid` IDs generated in entity constructors.
- Entities are `sealed`.
- Private setters on all properties; mutations via behavior methods only.
- No business logic in endpoints — it goes in domain or feature handlers.
- Test naming: `MetodoCenarioResultadoEsperado`
- **FastEndpoints naming:** Never use `Request` or `Response` as record/class names inside endpoints — `Response` is a reserved member of the `Endpoint` base class. Always use `FeatureRequest` and `FeatureResponse`. For shared responses, use a plain record like `TransacaoResponse`.
- **Migrations location:** EF Core migrations must be placed inside the `Infrastructure/Persistence/Migrations` folder, not at the project root.
- **No unnecessary `Include()`:** if the response record doesn't expose a navigation property, don't `.Include()` it.

## Frontend Design

When creating or modifying UI code (HTML, CSS, component layout):

1. **Always use the `frontend-design` skill first** to generate the design review/checklist.
2. **Do not proceed** with implementation if the skill fails to load.
3. The skill will provide guidance on MudBlazor component selection, accessibility (WCAG), and responsive design patterns.
4. Apply the design feedback before writing any code.

## Progress Tracking

**Update AGENTS.md and CONTEXT.md as you work.** After completing a task, update both files to reflect the current state of implementation. This ensures the documentation stays synchronized with the code and serves as the source of truth for the project status.

# Convenções da solution
- .NET 10, C# com nullable habilitado.
- Testes com xUnit; um projeto de teste por projeto de produção.
- Antes de concluir: `dotnet build` sem warnings e `dotnet test` verde.
- Nunca commitar segredos; usar user-secrets.

# Como trabalhar: use os subagentes
Para qualquer tarefa que altere código, siga sempre esta ordem:
1. Use o subagente `programador` para implementar.
2. Use o subagente `testador` para escrever e rodar os testes.
3. Se os testes falharem, devolva o erro ao `programador` e repita o passo 2.
   Limite de 3 tentativas; depois disso, pare e me explique o impasse.
4. Use o subagente `qualidade` para revisar antes de dar a tarefa como pronta.
5. Entregue um resumo: o que mudou, testes executados e pendências da revisão.

Não pule o testador nem o revisor, mesmo em mudanças pequenas.
Não faça merge nem push sem minha aprovação.