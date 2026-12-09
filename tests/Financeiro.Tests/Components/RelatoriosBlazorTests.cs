using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class RelatoriosBlazorTests
{
    [Fact]
    public async Task Transacoes_RenderizaTituloETabela()
    {
        await using var contexto = CriarContexto();

        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Lista analítica"));
    }

    [Fact]
    public async Task RelatoriosPorConta_RenderizaTituloEResumo()
    {
        await using var contexto = CriarContexto("""{"linhas":[],"total":{"contaId":"00000000-0000-0000-0000-000000000000","contaNome":"TOTAL","totalReceitas":100,"totalDespesas":40,"totalTransferencias":0,"totalInvestimentos":0,"saldoPeriodo":60}}""");

        var corte = contexto.Render<RelatoriosPorConta>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Por conta"));
    }

    [Fact]
    public async Task RelatoriosComposicao_RenderizaTitulo()
    {
        await using var contexto = CriarContexto("""{"receitas":[],"despesas":[]}""");

        var corte = contexto.Render<RelatoriosComposicao>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Composição"));
    }

    [Fact]
    public async Task RelatoriosComposicao_AoAbrirConsultaApiComPeriodoPadraoDosUltimos30Dias()
    {
        // Arrange
        var urls = new List<Uri>();
        await using var contexto = CriarContextoComGravacao(request =>
        {
            urls.Add(request.RequestUri!);
            return Resposta(HttpStatusCode.OK, """{"receitas":[],"despesas":[]}""");
        });
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var inicioEsperado = hoje.AddDays(-29).ToString("yyyy-MM-dd");
        var fimEsperado = hoje.ToString("yyyy-MM-dd");

        // Act
        var corte = contexto.Render<RelatoriosComposicao>();

        // Assert
        corte.WaitForAssertion(() => urls.Should().NotBeEmpty());
        var consulta = urls.First(url => url.AbsolutePath == "/api/relatorios/composicao");
        consulta.Query.Should().Contain($"dataInicio={inicioEsperado}");
        consulta.Query.Should().Contain($"dataFim={fimEsperado}");
    }

    [Fact]
    public async Task RelatoriosComposicao_RenderizaQuadrosDentroDeComposicaoGrid()
    {
        // Arrange
        await using var contexto = CriarContexto("""{"receitas":[],"despesas":[]}""");

        // Act
        var corte = contexto.Render<RelatoriosComposicao>();

        // Assert
        corte.WaitForAssertion(() =>
        {
            var grid = corte.Find(".composicao-grid");
            grid.QuerySelector("[aria-label='Receitas por categoria']").Should().NotBeNull();
            grid.QuerySelector("[aria-label='Despesas por categoria']").Should().NotBeNull();
        });
    }

    [Fact]
    public async Task RelatoriosFluxoCaixa_RenderizaTitulo()
    {
        await using var contexto = CriarContexto("""{"dataInicio":"2026-11-01","dataFim":"2026-11-17","saldoInicial":0,"totalEntradas":0,"totalSaidas":0,"saldoFinal":0,"diario":[]}""");

        var corte = contexto.Render<RelatoriosFluxoCaixa>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Fluxo realizado"));
    }

    [Fact]
    public async Task RelatoriosComparacao_RenderizaTitulo()
    {
        await using var contexto = CriarContexto("""{"periodoA":{"inicio":"2026-10-01","fim":"2026-10-31","totalReceitas":0,"totalDespesas":0,"saldo":0},"periodoB":{"inicio":"2026-11-01","fim":"2026-11-17","totalReceitas":0,"totalDespesas":0,"saldo":0},"receitas":[],"despesas":[]}""");

        var corte = contexto.Render<RelatoriosComparacao>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Comparação"));
    }

    [Fact]
    public async Task NovaTransacao_RenderizaFormulario()
    {
        await using var contexto = CriarContexto();

        var corte = contexto.Render<NovaTransacao>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Nova transação"));
    }

    [Fact]
    public async Task RevisaoTransacoes_RenderizaFila()
    {
        await using var contexto = CriarContexto();

        var corte = contexto.Render<RevisaoTransacoes>();

        corte.WaitForAssertion(() =>
            corte.Markup.Should().Contain("Nenhuma transação aguarda classificação"));
    }

    [Fact]
    public async Task RevisaoTransacoes_CriarTagEnviaPostESelecionaNovaTag()
    {
        // Arrange
        const string tagId = "c12a655b-0741-44b2-96a1-08214711bf8a";
        const string categoriaId = "c22a655b-0741-44b2-96a1-08214711bf8a";
        const string transacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
        const string pendentesJson = $$"""
            [{
              "id":"{{transacaoId}}","data":"2026-11-20","descricao":"Compra","descricaoNormalizada":"compra",
              "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
              "contaNome":"Carteira","categoriaId":"{{categoriaId}}","categoriaNome":"Alimentação","contexto":0,"pessoa":0,
              "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null
            }]
            """;
        const string tagJson = $$"""{"id":"{{tagId}}","nome":"Viagem"}""";
        const string categoriasJson = $$"""[{"id":"{{categoriaId}}","nome":"Alimentação","categoriaPaiId":null}]""";
        var criada = false;
        await using var contexto = CriarContextoComGravacao(request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/categorias")
                return Resposta(HttpStatusCode.OK, categoriasJson);
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/tags")
                return Resposta(HttpStatusCode.OK, criada ? $"[{tagJson}]" : "[]");
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/transacoes/pendentes")
                return Resposta(HttpStatusCode.OK, pendentesJson);
            if (request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath == "/api/tags")
            {
                criada = true;
                return Resposta(HttpStatusCode.OK, $$"""{"id":"{{tagId}}","nome":"Viagem","criadaEm":"2026-11-20T12:00:00Z"}""");
            }

            return Resposta(HttpStatusCode.OK, "[]");
        });

        // Act
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("compra"));
        await corte.InvokeAsync(() =>
            corte.FindAll("button").Single(button => button.TextContent.Contains("Classificar")).Click());
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Nova tag"));
        await corte.InvokeAsync(() => corte.FindAll("input[type=text]").Last().Input("Viagem"));
        await corte.InvokeAsync(() =>
            corte.FindAll("button").Single(button => button.TextContent.Contains("Adicionar tag")).Click());

        // Assert
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        corte.WaitForAssertion(() =>
        {
            handler.Requests.Should().Contain(request =>
                request.Method == HttpMethod.Post && request.Path == "/api/tags");
            corte.FindAll("input[type=checkbox]").Should().ContainSingle(input =>
                input.HasAttribute("checked") && input.ParentElement!.TextContent.Contains("Viagem"));
        });
        var post = handler.Requests.Single(request =>
            request.Method == HttpMethod.Post && request.Path == "/api/tags");
        using var corpo = System.Text.Json.JsonDocument.Parse(post.Body);
        corpo.RootElement.GetProperty("nome").GetString().Should().Be("Viagem");
        handler.Requests.Count(request =>
            request.Method == HttpMethod.Get && request.Path == "/api/tags").Should().Be(1);

        // Act
        await corte.InvokeAsync(() =>
            corte.FindAll("button").Single(button => button.TextContent.Contains("Salvar classificação")).Click());

        // Assert
        corte.WaitForAssertion(() => handler.Requests.Should().Contain(request =>
            request.Method == HttpMethod.Put &&
            request.Path == $"/api/transacoes/{transacaoId}/classificar"));
        var classificacao = handler.Requests.Single(request =>
            request.Method == HttpMethod.Put &&
            request.Path == $"/api/transacoes/{transacaoId}/classificar");
        using var classificacaoCorpo = System.Text.Json.JsonDocument.Parse(classificacao.Body);
        classificacaoCorpo.RootElement.GetProperty("tagIds").EnumerateArray()
            .Select(id => id.GetString())
            .Should().Contain(tagId);
    }

    [Fact]
    public async Task RevisaoTransacoes_ClassificarComErro400ExibeMensagemDaApiNoAlerta()
    {
        // Arrange
        const string categoriaId = "c22a655b-0741-44b2-96a1-08214711bf8a";
        const string transacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
        const string pendentesJson = $$"""
            [{
              "id":"{{transacaoId}}","data":"2026-11-20","descricao":"Compra","descricaoNormalizada":"compra",
              "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
              "contaNome":"Carteira","categoriaId":"{{categoriaId}}","categoriaNome":"Alimentação","contexto":0,"pessoa":0,
              "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null
            }]
            """;
        const string categoriasJson = $$"""[{"id":"{{categoriaId}}","nome":"Alimentação","categoriaPaiId":null}]""";
        await using var contexto = CriarContextoComGravacao(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && caminho == "/api/categorias")
                return Resposta(HttpStatusCode.OK, categoriasJson);
            if (request.Method == HttpMethod.Get && caminho == "/api/transacoes/pendentes")
                return Resposta(HttpStatusCode.OK, pendentesJson);
            if (request.Method == HttpMethod.Put && caminho == $"/api/transacoes/{transacaoId}/classificar")
                return Resposta(HttpStatusCode.BadRequest,
                    """{"errors":[{"name":"categoriaId","reason":"A categoria informada está inativa."}]}""");
            return Resposta(HttpStatusCode.OK, "[]");
        });
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("compra"));
        await corte.InvokeAsync(() =>
            corte.FindAll("button").Single(button => button.TextContent.Contains("Classificar")).Click());
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Salvar classificação"));

        // Act
        await corte.InvokeAsync(() =>
            corte.FindAll("button").Single(button => button.TextContent.Contains("Salvar classificação")).Click());

        // Assert
        corte.WaitForAssertion(() =>
            corte.Find("[role=alert]").TextContent.Should().Contain("A categoria informada está inativa."));
    }

    private static BunitContext CriarContexto(string json)
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton<IHttpClientFactory>(
            new FakeHttpClientFactory(json));
        return contexto;
    }

    private static BunitContext CriarContexto()
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton<IHttpClientFactory>(
            new RouteFakeHttpClientFactory());
        contexto.Render<MudPopoverProvider>();
        return contexto;
    }

    private static BunitContext CriarContextoComGravacao(
        Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(responder));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        contexto.Render<MudPopoverProvider>();
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }

    private sealed class FakeHttpClientFactory(string json) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(new FakeHandler(json));
    }

    private sealed class FakeHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
    }

    private sealed class RouteFakeHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(new RouteFakeHandler());
    }

    private sealed class RouteFakeHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var json = request.RequestUri?.AbsolutePath switch
            {
                "/api/categorias" => "[]",
                "/api/tags" => "[]",
                "/api/transacoes" => "[]",
                _ => "[]"
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
