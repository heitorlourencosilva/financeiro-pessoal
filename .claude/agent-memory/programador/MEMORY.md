# Memória — Programador

## Convenções do projeto
- Single-project (`src/Financeiro.Api`), vertical slices em `Features/<Nome>/`, entidades `sealed` com setters privados e métodos de comportamento (`Renomear`, `Desativar`).
- FastEndpoints: nunca usar `Request` ou `Response` como nomes de tipo dentro de endpoints — usar `FeatureRequest` e `FeatureResponse`.
- Erros de validação no handler: `AddError(...)` + `await SendErrorsAsync(StatusCodes.Status400BadRequest, ct)`.
- Frontend Blazor Server + MudBlazor: páginas de gestão seguem o molde de `Components/Pages/Contas.razor` (`.report-page`, `.report-header`, `.account-create-form.paper-panel`, `.paper-table`, snackbar com `Severity.Success`, `ExtrairDetalhe` para ProblemDetails).
