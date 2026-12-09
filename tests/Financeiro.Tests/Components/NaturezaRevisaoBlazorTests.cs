using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

// D-024: na fila de revisão a natureza é exibida e pode ser corrigida na classificação.
public sealed class NaturezaRevisaoBlazorTests
{
    private const string TransacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
    private const string OutraId = "c78ef6f8-d104-497b-bdc2-68ae71704595";
    private const string CategoriaId = "11111111-1111-1111-1111-111111111111";
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BunitContext, IRenderedComponent<MudPopoverProvider>> Provedores = new();

    [Fact]
    public async Task Tabela_TemColunaNaturezaComRotuloDeCadaTransacao()
    {
        await using var contexto = CriarContexto();
        var corte = await AbrirRevisaoAsync(contexto);

        corte.FindAll("th").Select(th => th.TextContent.Trim()).Should().Contain("Natureza");
        var celulas = corte.FindAll("td[data-label='Natureza']").Select(td => td.TextContent.Trim()).ToList();
        celulas.Should().Equal("Transferência", "Receita");
    }

    [Fact]
    public async Task Painel_SelectNaturezaVemPreenchidoComANaturezaAtual()
    {
        await using var contexto = CriarContexto();
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() => ValorSelect(corte, "Natureza").Should().Be("Transferência"));
    }

    [Fact]
    public async Task Salvar_ComNaturezaAlterada_EnviaNaturezaEscolhidaNoPut()
    {
        await using var contexto = CriarContexto();
        var corte = await AbrirRevisaoAsync(contexto);
        await Classificar(corte, 0);
        corte.WaitForAssertion(() => ValorSelect(corte, "Natureza").Should().Be("Transferência"));

        await EscolherNoSelect(corte, contexto, "Natureza", "Despesa");
        await EscolherNoSelect(corte, contexto, "Categoria", "Mercado");
        await Salvar(corte);

        var put = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Single(r => r.Method == HttpMethod.Put && r.Path.EndsWith("/classificar"));
        var natureza = JsonDocument.Parse(put.Body).RootElement.GetProperty("natureza");
        (natureza.ValueKind == JsonValueKind.Number ? natureza.GetInt32() == 2 : natureza.GetString() == "Despesa")
            .Should().BeTrue("a natureza escolhida (Despesa) deve ir no corpo do PUT");
    }

    private static async Task<IRenderedComponent<RevisaoTransacoes>> AbrirRevisaoAsync(BunitContext contexto)
    {
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        await Task.CompletedTask;
        return corte;
    }

    private static Task Classificar(IRenderedComponent<RevisaoTransacoes> corte, int indice) =>
        corte.InvokeAsync(() => corte.FindAll("button")
            .Where(b => b.TextContent.Contains("Classificar") && !b.TextContent.Contains("Salvar"))
            .ElementAt(indice).Click());

    private static async Task Salvar(IRenderedComponent<RevisaoTransacoes> corte)
    {
        await corte.InvokeAsync(() => corte.FindAll("button")
            .First(b => b.TextContent.Contains("Salvar classificação")).Click());
        corte.WaitForAssertion(() => corte.Markup.Should().NotBeNull());
    }

    private static string? ValorSelect(IRenderedComponent<RevisaoTransacoes> corte, string rotulo)
    {
        var label = corte.FindAll("label").FirstOrDefault(l => l.TextContent.Trim() == rotulo);
        return label?.Closest(".mud-input-control")?.QuerySelector("input")?.GetAttribute("value");
    }

    private static async Task EscolherNoSelect(
        IRenderedComponent<RevisaoTransacoes> corte, BunitContext contexto, string rotulo, string opcao)
    {
        var provedor = Provedores.GetValue(contexto, _ => throw new InvalidOperationException());
        var label = corte.FindAll("label").First(l => l.TextContent.Trim() == rotulo);
        await corte.InvokeAsync(() => label.Closest(".mud-input-control")!.MouseDown());
        provedor.WaitForAssertion(() => provedor.FindAll(".mud-list-item").Should().NotBeEmpty());
        await provedor.InvokeAsync(() => provedor.FindAll(".mud-list-item")
            .First(i => i.TextContent.Trim() == opcao).Click());
    }

    private static string ListaJson()
    {
        static string Item(string id, string desc, int natureza) => $$"""
            {"id":"{{id}}","data":"2026-11-20","descricao":"{{desc}}","descricaoNormalizada":"{{desc}}",
             "valor":12.5,"moeda":"BRL","natureza":{{natureza}},"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
             "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,
             "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
            """;
        return "[" + Item(TransacaoId, "mercado", 3) + "," + Item(OutraId, "padaria", 1) + "]";
    }

    private const string SemSugestao =
        """{"temSugestao":false,"categoriaId":null,"categoriaNome":null,"contexto":null,"pessoa":null,"origem":null,"regraId":null}""";

    private static BunitContext CriarContexto()
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get)
            {
                if (caminho == "/api/categorias")
                    return Resposta(HttpStatusCode.OK, $$"""[{"id":"{{CategoriaId}}","nome":"Mercado","categoriaPaiId":null}]""");
                if (caminho == "/api/tags") return Resposta(HttpStatusCode.OK, "[]");
                if (caminho == "/api/transacoes/pendentes") return Resposta(HttpStatusCode.OK, ListaJson());
                if (caminho.EndsWith("/sugestao-classificacao")) return Resposta(HttpStatusCode.OK, SemSugestao);
            }
            if (request.Method == HttpMethod.Put && caminho.EndsWith("/classificar"))
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            return Resposta(HttpStatusCode.NotFound, "{}");
        }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        Provedores.Add(contexto, contexto.Render<MudPopoverProvider>());
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
