using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Pages;
using Financeiro.Domain.Entities;
using Financeiro.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class CategoriasBlazorTests
{
    private static readonly Guid CategoriaPaiId = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private static readonly Guid SubcategoriaId = Guid.Parse("b2222222-2222-2222-2222-222222222222");
    private static readonly Guid CategoriaInativaId = Guid.Parse("c3333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task Categorias_RenderizaFormularioETabelaComHierarquiaESituacao()
    {
        string? getPathAndQuery = null;
        await using var contexto = CriarContexto(request =>
        {
            if (request.Method == HttpMethod.Get)
                getPathAndQuery = request.RequestUri?.PathAndQuery;
            return Resposta(HttpStatusCode.OK, CategoriasJson());
        });

        var corte = contexto.Render<Categorias>();

        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().Contain("Criar categoria");
            corte.Markup.Should().Contain("Nome da categoria");
            corte.Markup.Should().Contain("Categoria pai (opcional)");
            corte.Markup.Should().Contain("Alimentação");
            corte.Markup.Should().Contain("Supermercado");
            corte.Markup.Should().Contain("Transporte");
            corte.Markup.Should().Contain("Ativa");
            corte.Markup.Should().Contain("Inativa");
        });

        getPathAndQuery.Should().Be("/api/categorias?incluirInativas=true");
        var linhas = corte.FindAll("tbody tr");
        linhas.Should().HaveCount(3);
        linhas[0].TextContent.Should().Contain("Alimentação");
        linhas[0].TextContent.Should().Contain("—");
        linhas[0].TextContent.Should().Contain("Ativa");
        linhas[1].TextContent.Should().Contain("Supermercado");
        linhas[1].TextContent.Should().Contain("Alimentação");
        linhas[1].TextContent.Should().Contain("Ativa");
        linhas[2].TextContent.Should().Contain("Transporte");
        linhas[2].TextContent.Should().Contain("Inativa");
    }

    [Fact]
    public async Task Categorias_ListaEmOrdemHierarquicaRaizSeguidaDasSuasSubcategorias()
    {
        // Arrange
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, CategoriasMistasJson()));

        // Act
        var corte = contexto.Render<Categorias>();

        // Assert
        corte.WaitForAssertion(() => corte.FindAll("tbody tr").Should().HaveCount(6));
        var nomes = corte.FindAll("tbody tr")
            .Select(linha => linha.QuerySelector("td")!.TextContent.Trim())
            .ToArray();
        nomes.Should().Equal("Alimentação", "Mercado", "Restaurantes", "Moradia", "Aluguel", "Energia");
    }

    [Fact]
    public async Task Categorias_SubcategoriasTemClasseCategoriaFilhaERaizesNao()
    {
        // Arrange
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, CategoriasMistasJson()));

        // Act
        var corte = contexto.Render<Categorias>();

        // Assert
        corte.WaitForAssertion(() => corte.FindAll("tbody tr").Should().HaveCount(6));
        var linhas = corte.FindAll("tbody tr")
            .ToDictionary(l => l.QuerySelector("td")!.TextContent.Trim(), l => l.ClassList.Contains("categoria-filha"));
        linhas["Alimentação"].Should().BeFalse();
        linhas["Moradia"].Should().BeFalse();
        linhas["Mercado"].Should().BeTrue();
        linhas["Restaurantes"].Should().BeTrue();
        linhas["Aluguel"].Should().BeTrue();
        linhas["Energia"].Should().BeTrue();
    }

    [Fact]
    public async Task Categorias_SubcategoriaComPaiForaDaListaApareceAoFinalSemQuebrar()
    {
        // Arrange
        const string json = """
            [
              {"id":"d4444444-4444-4444-4444-444444444444","nome":"Orfã","categoriaPaiId":"e5555555-5555-5555-5555-555555555555","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
              {"id":"a1111111-1111-1111-1111-111111111111","nome":"Moradia","categoriaPaiId":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
              {"id":"b2222222-2222-2222-2222-222222222222","nome":"Aluguel","categoriaPaiId":"a1111111-1111-1111-1111-111111111111","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"}
            ]
            """;
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, json));

        // Act
        var corte = contexto.Render<Categorias>();

        // Assert
        corte.WaitForAssertion(() => corte.FindAll("tbody tr").Should().HaveCount(3));
        corte.FindAll("tbody tr")
            .Select(linha => linha.QuerySelector("td")!.TextContent.Trim())
            .Should().Equal("Moradia", "Aluguel", "Orfã");
    }

    [Fact]
    public async Task Categorias_CriarSemNomeMostraValidacaoSemChamarEndpoint()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, "[]"));
        var corte = contexto.Render<Categorias>();

        Botao(corte, "Criar categoria").Click();

        corte.WaitForAssertion(() => corte.Find("[role=alert]").TextContent.Should().Contain("Informe o nome da categoria."));
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().ContainSingle(request => request.Method == HttpMethod.Get);
    }

    [Fact]
    public async Task Categorias_CriarRaizEnviaCamposCorretosELimpaCampoAposSucesso()
    {
        await using var contexto = CriarContexto(request =>
            Resposta(HttpStatusCode.OK, request.Method == HttpMethod.Get ? CategoriasJson() : "{}"));
        var corte = contexto.Render<Categorias>();

        corte.Find("input[type=text]").Input("Lazer");
        Botao(corte, "Criar categoria").Click();

        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        handler.Requests.Should().Contain(request =>
            request.Method == HttpMethod.Post &&
            request.Path == "/api/categorias" &&
            request.Body.Contains("\"nome\":\"Lazer\"") &&
            request.Body.Contains("\"categoriaPaiId\":null"));
        corte.WaitForAssertion(() => corte.Find("input[type=text]").GetAttribute("value").Should().BeEmpty());
    }

    [Fact]
    public async Task Categorias_CriarComPaiEnviaCategoriaPaiIdELimpaCampoAposSucesso()
    {
        await using var contexto = CriarContexto(request =>
            Resposta(HttpStatusCode.OK, request.Method == HttpMethod.Get ? CategoriasJson() : "{}"));
        var corte = contexto.Render<Categorias>();

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Alimentação"));
        var select = corte.FindComponent<MudSelect<Guid?>>();
        await corte.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(CategoriaPaiId));

        corte.Find("input[type=text]").Input("Padaria");
        await corte.InvokeAsync(() => Botao(corte, "Criar categoria").Click());

        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        corte.WaitForAssertion(() => handler.Requests.Should().Contain(request =>
                request.Method == HttpMethod.Post &&
                request.Path == "/api/categorias" &&
                request.Body.Contains("\"nome\":\"Padaria\"") &&
                request.Body.Contains($"\"categoriaPaiId\":\"{CategoriaPaiId}\"")));
        corte.WaitForAssertion(() =>
        {
            corte.Find("input[type=text]").GetAttribute("value").Should().BeEmpty();
            select.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        });
    }

    [Fact]
    public async Task Categorias_FalhaAoCriarExibeDetalheDaApi()
    {
        await using var contexto = CriarContexto(request =>
            request.Method == HttpMethod.Post
                ? Resposta(HttpStatusCode.BadRequest, "{\"detail\":\"A categoria pai informada está inativa.\"}")
                : Resposta(HttpStatusCode.OK, "[]"));
        var corte = contexto.Render<Categorias>();
        corte.Find("input[type=text]").Input("Subcategoria inválida");

        Botao(corte, "Criar categoria").Click();

        corte.WaitForAssertion(() =>
            corte.Find("[role=alert]").TextContent.Should().Contain("A categoria pai informada está inativa."));
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().Contain(request => request.Method == HttpMethod.Post && request.Path == "/api/categorias");
    }

    [Fact]
    public async Task Categorias_RenomearInlineEnviaPutParaEndpointDaCategoria()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, CategoriasJson()));
        var corte = contexto.Render<Categorias>();

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Alimentação"));
        corte.FindAll("button").First(b => b.TextContent.Contains("Renomear")).Click();
        corte.FindAll("input[type=text]").Last().Input("Alimentação e Mercado");
        Botao(corte, "Salvar").Click();

        var pedido = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().ContainSingle(request =>
                request.Method == HttpMethod.Put &&
                request.Path == $"/api/categorias/{CategoriaPaiId}").Subject;
        using var corpo = System.Text.Json.JsonDocument.Parse(pedido.Body);
        corpo.RootElement.GetProperty("nome").GetString().Should().Be("Alimentação e Mercado");
        corte.WaitForAssertion(() => corte.FindAll("button").Should().NotContain(b => b.TextContent.Contains("Salvar")));
    }

    [Fact]
    public async Task Categorias_DesativarChamaDeleteParaEndpointDaCategoria()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, CategoriasJson()));
        var corte = contexto.Render<Categorias>();

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Alimentação"));
        corte.FindAll("button").First(b => b.TextContent.Contains("Desativar")).Click();

        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().Contain(request =>
                request.Method == HttpMethod.Delete &&
                request.Path == $"/api/categorias/{CategoriaPaiId}/desativar");
    }

    private static BunitContext CriarContexto(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddSingleton(new RecordingHttpMessageHandler(responder));
        ctx.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        ctx.Render<MudPopoverProvider>();
        ctx.Render<MudSnackbarProvider>();
        return ctx;
    }

    private static AngleSharp.Dom.IElement Botao<TComponent>(IRenderedComponent<TComponent> corte, string texto)
        where TComponent : IComponent =>
        corte.FindAll("button").Single(b => b.TextContent.Contains(texto, System.StringComparison.Ordinal));

    private static string CategoriasJson() => $$"""
        [
          {"id":"{{CategoriaPaiId}}","nome":"Alimentação","categoriaPaiId":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"{{SubcategoriaId}}","nome":"Supermercado","categoriaPaiId":"{{CategoriaPaiId}}","ativa":true,"criadaEm":"2026-01-02T00:00:00Z"},
          {"id":"{{CategoriaInativaId}}","nome":"Transporte","categoriaPaiId":null,"ativa":false,"criadaEm":"2026-01-03T00:00:00Z"}
        ]
        """;

    private static string CategoriasMistasJson() => """
        [
          {"id":"b0000000-0000-0000-0000-000000000003","nome":"Restaurantes","categoriaPaiId":"a0000000-0000-0000-0000-000000000001","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"b0000000-0000-0000-0000-000000000004","nome":"Energia","categoriaPaiId":"a0000000-0000-0000-0000-000000000002","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"a0000000-0000-0000-0000-000000000002","nome":"Moradia","categoriaPaiId":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"b0000000-0000-0000-0000-000000000002","nome":"Mercado","categoriaPaiId":"a0000000-0000-0000-0000-000000000001","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"b0000000-0000-0000-0000-000000000005","nome":"Aluguel","categoriaPaiId":"a0000000-0000-0000-0000-000000000002","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"a0000000-0000-0000-0000-000000000001","nome":"Alimentação","categoriaPaiId":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"}
        ]
        """;

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
