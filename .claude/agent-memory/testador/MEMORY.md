# Memória do testador

- Comando completo da suíte: `dotnet test` (solution `Financeiro.slnx`).
- Testes Blazor: `dotnet test --filter "FullyQualifiedName~CategoriasBlazorTests|FullyQualifiedName~ContasBlazorTests|FullyQualifiedName~ImportarTransacoesBlazorTests|FullyQualifiedName~RelatoriosBlazorTests"`.
- Para os filtros/testes de revisões e opções: `dotnet test --filter "FullyQualifiedName~OpcoesFiltrosTransacoesTests|FullyQualifiedName~RelatoriosBlazorTests"`.
- Validação focada solicitada (recompila): `dotnet test tests/Financeiro.Tests/Financeiro.Tests.csproj --filter "FullyQualifiedName~RevisaoTransacoes_CriarTagEnviaPostESelecionaNovaTag|FullyQualifiedName~OpcoesFiltrosTransacoesTests"`.
- Build completo: `dotnet build`.
- Fixtures/helpers de integração: `tests/Financeiro.Tests/Features/PostgresFixture.cs` (container PostgreSQL/Testcontainers) e `IntegrationTestBase.cs` (WebApplicationFactory, migrações e limpeza do banco).
- Helpers bUnit graváveis: `RecordingHttpMessageHandler` e `RecordingHttpClientFactory` em `tests/Financeiro.Tests/Components/ContasEImportacaoBlazorTests.cs`; bUnit 2 usa `BunitContext`, `Render<T>()` e descarte assíncrono (`await using`).
- O fluxo bUnit de criar tag fica em `Components/RelatoriosBlazorTests.cs`; verifica POST da tag, GET para recarregar opções, checkbox selecionado e PUT de classificação com o `tagId`.
- Testes instáveis conhecidos: o fluxo `Categorias_CriarComPaiEnviaCategoriaPaiIdELimpaCampoAposSucesso` foi sensível a re-render/eventos assíncronos no bUnit 2; faça eventos via `InvokeAsync` e espere por efeitos assíncronos com `WaitForAssertion`.
- Armadilhas: leituras de entidade já rastreada no contexto do Arrange permanecem antigas após a API atualizar via outro escopo; use `AsNoTracking()` ou recarregue a entidade. `dotnet test` passou 221/221 após esse ajuste e a sincronização do teste bUnit. Restore/build pode avisar NU1902 (AngleSharp), CS0618 (PostgreSqlBuilder) e MUD0012.
- Execução com rebuild em 2026-11-28: build dos dois projetos concluído e os 6 testes focados passaram (0 falhas).
- Armadilha já encontrada: execução focada `--no-build` em 2026-11-28 resultou em 5 aprovados/1 falha porque DLL compilada esperava 2 GET `/api/tags`, embora o fonte atual espere 1; rebuild antes de validar o fonte atualizado.
- Execução completa em 2026-11-29: `dotnet test Financeiro.slnx` — 222 aprovados, 0 falhas, 0 ignorados.
