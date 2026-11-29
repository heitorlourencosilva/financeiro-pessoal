# Memória — Programador

## Convenções do projeto
- Single-project (`src/Financeiro.Api`), vertical slices em `Features/<Nome>/`, entidades `sealed` com setters privados e métodos de comportamento (`Renomear`, `Desativar`).
- FastEndpoints: nunca usar `Request` ou `Response` como nomes de tipo dentro de endpoints — usar `FeatureRequest` e `FeatureResponse`.
- Erros de validação/negócio no handler: `AddError(...)` + `Send.ErrorsAsync` com status apropriado (400 para request inválido, 409 para duplicata).
- Tag normaliza nome com `Trim().ToLowerInvariant()`; a verificação de duplicata deve comparar ignorando caixa contra o nome normalizado.
- Criação de tag mantém checagem preventiva e converte violação única PostgreSQL (`23505`) em HTTP 409; no frontend, callbacks assíncronos de tags só atualizam a seleção da transação se o ID selecionado não mudou durante a requisição.
- Frontend Blazor Server + MudBlazor: páginas de gestão seguem o molde de `Components/Pages/Contas.razor` (`.report-page`, `.report-header`, `.account-create-form.paper-panel`, `.paper-table`, snackbar com `Severity.Success`, `ExtrairDetalhe` para ProblemDetails).

## Validação recorrente
- Testes de integração injetam `PostgresFixture` e herdam `IntegrationTestBase`; o base declara a coleção compartilhada.
- Testes Bunit/AngleSharp: verificar checkbox por `GetAttribute("checked")` e obter serviços via `GetRequiredService<T>()`.
- bUnit 2.15.2 não disponibiliza `GetState` em `IRenderedComponent`; para estado de `MudSelect`, pode-se validar o valor renderizado no input, evitando o MUD0012 por acesso externo à propriedade `Value`.
- `dotnet build tests/Financeiro.Tests/Financeiro.Tests.csproj` falha atualmente nos usos de `IElement.IsChecked` e `GetRequiredResource` nos testes de componentes; o pacote AngleSharp 1.2.0 também reporta NU1902. `Financeiro.Api` compila.
- FastEndpoints 9 envia via propriedade `Send` (ex.: `Send.OkAsync`, `Send.NotFoundAsync`, `Send.ErrorsAsync`) e validators resolvidos pelo endpoint devem ter lifetime singleton. Manter EF Core Design na mesma linha de destino do runtime (.NET 10 não aceita versão 11).
- Em testes EF Core, recarregar ou consultar sem tracking ao validar alterações feitas por outro escopo HTTP; consultas tracked repetem os valores antigos do identity map.
