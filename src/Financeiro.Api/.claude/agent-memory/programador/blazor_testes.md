---
name: blazor-testes-bunit
description: Armadilhas dos testes bUnit/MudBlazor em RevisaoTransacoes e similares
metadata:
  type: project
---

- MudSelect em bUnit mostra o valor bruto (GUID) no input; use `ToStringFunc` para exibir o nome.
- Testes que chamam `Render<MudPopoverProvider>()` duas vezes falham (section ID duplicado): bug de teste, reportar ao testador.
- Páginas Blazor chamam a API via `IHttpClientFactory` + `CriarClient()` (BaseAddress = Navigation.BaseUri).
- MudTextField/MudNumericField tem só `oninput` (Immediate=true) OU só `onchange` (false), nunca os dois: helper de teste que chama `.Input()` e depois `.Change()` no mesmo campo falha (MissingEventHandlerException). Bug de teste, reportar.
- Erros de API: padrão `ExtrairDetalhe` (errors/detail/title) copiado em Contas/Categorias/etc.
