# Arquitetura

> Leia quando a tarefa envolver estrutura de pastas, namespaces, entidades,
> persistência, pipeline de transações ou o frontend Blazor.

## Projeto único (D-009)

Apesar de a stack listar camadas, a implementação é **um projeto de produção**
(`src/Financeiro.Api`) e **um de testes** (`tests/Financeiro.Tests`). Namespaces
organizam; migração futura para múltiplos projetos é possível sem reescrita.

| Namespace | Conteúdo |
|---|---|
| `Financeiro.Domain.Entities` | Conta, Categoria, Transacao, Tag, RegraClassificacaoAutomatica |
| `Financeiro.Domain.Enums` | NaturezaTransacao, TipoConta, Pessoa, Contexto |
| `Financeiro.Domain.ValueObjects` | Dinheiro, Periodo |
| `Financeiro.Domain.Services` | DescricaoNormalizador (D-014) |
| `Financeiro.Features.<NomeDaFeature>` | Vertical slices (uma pasta por caso de uso) |
| `Financeiro.Infrastructure.Persistence` | DbContext EF Core + migrations |
| `Financeiro.Infrastructure.Importers` | Importação CSV Itaú (OFX planejado) |
| `Financeiro.Api.Components` | Blazor Server + MudBlazor (páginas e layout) |

## Estrutura física

```
Financeiro.slnx
src/Financeiro.Api/
  Program.cs
  Domain/{Entities,Enums,ValueObjects,Services}/
  Features/                 # Categorias, Classificacao, Contas, RegrasClassificacao,
                            # Relatorios, Tags, Transacoes
  Infrastructure/
    Persistence/            # FinanceiroDbContext.cs, Migrations/
    Importers/              # ItauCsvParser.cs
  Components/               # App.razor, Routes.razor, Layout/, Pages/
  wwwroot/app.css
tests/Financeiro.Tests/
  Domain/  Features/  Infrastructure/  Components/  Configuration/
```

## Decisões de design do domínio

- **Entidades `sealed`**, setters `private`, mudanças só por métodos de comportamento
  (`Classificar`, `Desclassificar`, `AdicionarTag`, `NormalizarDescricao`…).
- **Construtor `private`** para o EF Core; **construtor `public`** para criação de domínio.
- **Sem saldo em entidade.** `Conta.Saldo` é cálculo.
- **`Dinheiro`** é `decimal`, sempre valor absoluto; o sinal vem de `NaturezaTransacao.SinalFluxo()`.
- **Transferencia e Investimento são neutras** — `EhNeutra()` = true, `SinalFluxo()` = 0 (D-001, D-003).
- **Contexto e Pessoa são enums** no MVP (D-007).
- **Normalização é do domínio** — aplicada pelo construtor de `Transacao` e por `Atualizar`, nunca no endpoint (D-014).
- **`TransacaoResponse` compartilhado** em `Features/Transacoes/TransacaoResponse.cs` (D-018).
- **`Desclassificar` limpa tags** (D-016); **reclassificar sobrescreve** (D-017); **TagId inexistente → 404** (D-012).
- **Classificação automática** (D-021): regras em `regras_classificacao_automatica`, ordenadas por prioridade
  decrescente, casamento por limites de termos normalizados. Histórico apenas sugere, nunca aplica.
  Transferência e Investimento ficam fora de regras e sugestões.

## Pipeline de entrada de dados

1. Importação — CSV Itaú ✅; OFX ⏳
2. Normalização ✅ (no domínio)
3. Regras automáticas por prioridade ✅ (criação manual e importação CSV)
4. Sugestão: regra automática primeiro, depois histórico de descrição normalizada ✅
5. Fila de revisão ✅ (`GET /api/transacoes/pendentes`, `PUT /{Id}/classificar`, `PUT /{Id}/desclassificar`)
6. Classificação final ⏳ (endpoint manual existe; sugestões são revisadas pelo usuário)

## Frontend (Blazor Server + MudBlazor)

- Navegação agrupada em **Relatórios**, **Movimentações** (transações, nova, revisão, importação) e **Gestão** (contas, categorias).
- Importação envia `arquivo` + `contaId` (multipart) para `/api/transacoes/importar`; limite de 50 MiB; conta inativa é rejeitada.
- Contas: criar, renomear e desativar (reativação não existe na API).
- `app.css` oculta apenas o texto do `legend` dos campos outlined (mantém borda/notch e o fieldset `.tag-picker`);
  `App.razor` versiona a URL da folha para invalidar cache.
- Static web assets do MudBlazor exigem ambiente `Development` no `dotnet run` — ver [configuracao-local.md](configuracao-local.md).
