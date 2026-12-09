using FastEndpoints;
using FastEndpoints.Swagger;
using Financeiro.Api.Components;
using Financeiro.Infrastructure.Persistence;
using Financeiro.Infrastructure.Importers;
using Financeiro.Features.Classificacao;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuração ----------
var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Connection string 'Postgres' não configurada.");

// ---------- EF Core + PostgreSQL ----------
builder.Services.AddDbContext<FinanceiroDbContext>(options =>
    options.UseNpgsql(connectionString));

// ---------- FastEndpoints + FluentValidation ----------
builder.Services
    .AddFastEndpoints()
    .SwaggerDocument(o =>
    {
        o.DocumentSettings = s =>
        {
            s.Title = "Financeiro.Api";
            s.Version = "v1";
        };
    });

builder.Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton);
builder.Services.AddSingleton<ItauCsvParser>();
builder.Services.AddScoped<ServicoClassificacao>();

// ---------- Blazor Server ----------
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServicesPtBr();
builder.Services.AddHttpClient();

// ---------- App ----------
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Páginas 404 em HTML só fora da API: /api nunca recebe HTML.
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api"),
    b => b.UseStatusCodePagesWithReExecute("/erro/{0}", createScopeForStatusCodePages: true));

app.UseStaticFiles();

// Roteamento explícito depois do status code pages, para que o re-execute reavalie o endpoint.
app.UseRouting();
app.UseAntiforgery();

// FastEndpoints
app.UseFastEndpoints(c =>
{
    c.Errors.UseProblemDetails();
});
app.UseSwaggerGen();

// Blazor
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Necessário para WebApplicationFactory nos testes de integração
public partial class Program { }