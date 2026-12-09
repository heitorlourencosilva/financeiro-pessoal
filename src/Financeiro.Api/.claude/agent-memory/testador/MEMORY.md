# Memória do testador

- Rodar tudo: `dotnet test` (raiz; integração exige Docker). Uma classe: `dotnet test --filter "FullyQualifiedName~Classe"`.
- Testes bUnit: `tests/Financeiro.Tests/Components/`. Helpers `RecordingHttpMessageHandler`, `RecordingHttpClientFactory`, `RecordedRequest` ficam (internal) no fim de `ContasEImportacaoBlazorTests.cs`; padrão de contexto em `CategoriasBlazorTests.cs` (`CriarContexto`, `Botao`).
- Armadilha: API não usa JsonStringEnumConverter; enums Contexto/Pessoa trafegam como número (começam em 1). Testes devem aceitar número ou texto.
- Armadilha bUnit/MudSelect: abrir o select = `.mud-input-control` `.MouseDown()` (não Click); não renderizar 2º MudPopoverProvider (guardar o de CriarContexto, ex. ConditionalWeakTable). Texto escolhido = atributo value do input. Exemplo completo em `EditarTransacaoBlazorTests.cs`.
- Suíte completa leva ~3 min (>120s): rodar em background e aguardar o arquivo de saída.
- Armadilha: `dotnet build` mostra só o primeiro erro CS0246 quando o componente não existe.
- Teste de botão MudButton com Href: renderiza `<a href>`; asserir o href em vez de clicar (bUnit não navega), aceitar também button+NavigationManager.
- Evitei testar valor<=0 em MudNumericField (Min=0.01m pode ajustar o valor e mascarar a validação).
