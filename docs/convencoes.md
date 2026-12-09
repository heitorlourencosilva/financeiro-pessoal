# Convenções de Código e de Teste

> Leia ao escrever código de produção ou testes.

## Código

- .NET 10, C# com nullable habilitado. `TreatWarningsAsErrors` = false, mas o build deve sair **sem warnings**.
- **Dinheiro:** sempre o Value Object `Dinheiro` (`decimal`). Nunca `decimal` solto em entidade; nunca `double`/`float` (D-004).
- **Datas:** `DateOnly` para data de transação; `DateTime` UTC para auditoria.
- **IDs:** `Guid` gerado no construtor da entidade.
- **Entidades:** `sealed`, setters `private`, construtor `private` para EF e `public` para domínio.
- **Validação:** invariantes no construtor + FluentValidation nos requests.
  Validadores precisam de lifetime **singleton** (exigência do FastEndpoints 9; scoped gera HTTP 500).
- **Endpoints:** sem lógica de negócio — ela vai no domínio ou em handler da feature.
  Respostas via `Send.OkAsync`, `Send.NotFoundAsync`, `Send.ErrorsAsync`.
- **Nomes no FastEndpoints:** nunca `Request`/`Response` como nome de record (colidem com membros da base);
  use `FeatureRequest`/`FeatureResponse`. Resposta compartilhada: record simples (ex.: `TransacaoResponse`).
- **PUT sem corpo:** `FeatureRequest` vazio exige `Content-Type: application/json`; o cliente envia `{}` (D-013).
- **`Include()`:** só se o response expõe a navegação (D-015).
- **Migrations:** em `Infrastructure/Persistence/Migrations`, nunca na raiz do projeto.
- **Segredos:** nunca no repositório; usar user-secrets ([configuracao-local.md](configuracao-local.md)).

## O que NÃO fazer

- Criar projetos adicionais sem pedido explícito.
- Adicionar orçamento, metas, posição de investimento ou multiusuário.
- Trocar a stack ou usar frontend JS (Angular, React…).
- Colocar saldo como propriedade de entidade.
- Contar transferência como receita ou despesa: enquanto a natureza for Transferencia/Investimento ela é neutra.
  A natureza só muda por correção explícita do usuário na classificação (D-024).
- Criar tabela para Contexto/Pessoa no MVP.
- Pular testes para "ir mais rápido".

## Testes

- **xUnit + FluentAssertions** em todos os níveis; um projeto de teste (`tests/Financeiro.Tests`).
- **Nomenclatura:** `MetodoCenarioResultadoEsperado` (ex.: `Classificar_SemCategoria_LancaExcecao`).
- **Padrão:** Arrange / Act / Assert explícito; **um comportamento por teste**.
- **Bug corrigido = teste que reproduz o bug antes da correção** (D-005).

| Nível | Pasta | Ferramentas |
|---|---|---|
| Domínio | `tests/Financeiro.Tests/Domain/` | xUnit + FluentAssertions, sem dependências externas |
| Integração | `tests/Financeiro.Tests/Features/` | Testcontainers (PostgreSQL real) + WebApplicationFactory, via `PostgresFixture` e `IntegrationTestBase`; cada classe herda de `IntegrationTestBase` e chama `ClearDatabaseAsync()` no Arrange. Exige Docker. |
| Componentes | `tests/Financeiro.Tests/Components/` | bUnit |
| Configuração | `tests/Financeiro.Tests/Configuration/` | ex.: `LaunchSettingsTests` |

Testes de integração **não** usam user-secrets: o `PostgresFixture` injeta a connection string do container.
