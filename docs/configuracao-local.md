# Configuração Local, Execução e HTTPS

> Leia ao configurar o ambiente, rodar a aplicação ou mexer em `Program.cs`/hospedagem.

## Connection string (user-secrets)

A connection string **não** fica no `appsettings.json`. Ela vive em `dotnet user-secrets`,
vinculada ao `UserSecretsId` de `Financeiro.Api.csproj`.

```bash
# Configurar (uma vez, dev local)
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=financeiro;Username=financeiro;Password=financeiro" --project src/Financeiro.Api

# Listar
dotnet user-secrets list --project src/Financeiro.Api
```

- **Dev local:** `dotnet run` e `dotnet watch` leem os secrets automaticamente.
- **Testes de integração:** não dependem disso — `PostgresFixture` injeta a connection string do Testcontainer.
- **CI / produção:** variável de ambiente `ConnectionStrings__Postgres`.
- **Sem connection string:** `Program.cs` lança `InvalidOperationException("Connection string 'Postgres' não configurada.")` no startup.

## Perfil de execução

`src/Financeiro.Api/Properties/launchSettings.json` define `ASPNETCORE_ENVIRONMENT=Development` no perfil padrão —
necessário para carregar os static web assets do MudBlazor no `dotnet run`.
`dotnet run --no-launch-profile` ignora o perfil (cai em Production se nada for informado).

## HTTPS / terminação TLS

A API **não** usa `UseHttpsRedirection()` nem `UseHsts()`. O TLS é terminado por um **proxy reverso externo**
(nginx, Caddy, Traefik…), que fala HTTP com a API na rede interna e redireciona HTTP→HTTPS.

- Dev local e `WebApplicationFactory` usam HTTP puro (sem redirect, evitando 307 nos testes).
- Se a API for exposta sem proxy, reintroduzir `UseHttpsRedirection()` e `UseHsts()`,
  idealmente condicionados a `!app.Environment.IsDevelopment()`.
