using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using Financeiro.Api.Components.Pages;
using Financeiro.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class RegrasClassificacaoBlazorTests
{
    private static readonly Guid MercadoId = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private static readonly Guid TransporteId = Guid.Parse("b2222222-2222-2222-2222-222222222222");
    private static readonly Guid RegraAtivaId = Guid.Parse("d4444444-4444-4444-4444-444444444444");
    private static readonly Guid RegraInativaId = Guid.Parse("e5555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task RegrasClassificacao_RenderizaTabelaComCamposESituacao()
    {
        await using var contexto = CriarContexto(RespostaPadrao);

        var corte = contexto.Render<RegrasClassificacao>();

        corte.WaitForAssertion(() => corte.FindAll("tbody tr").Should().HaveCount(2));
        var linhas = corte.FindAll("tbody tr");
        linhas[0].TextContent.Should().Contain("supermercado extra");
        linhas[0].TextContent.Should().Contain("Alimentação");
        linhas[0].TextContent.Should().Contain("Familiar");
        linhas[0].TextContent.Should().Contain("Cônjuge");
        linhas[0].TextContent.Should().Contain("10");
        linhas[0].TextContent.Should().Contain("Ativa");
        linhas[1].TextContent.Should().Contain("uber");
        linhas[1].TextContent.Should().Contain("Transporte");
        linhas[1].TextContent.Should().Contain("Inativa");
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().Contain(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao");
    }

    [Fact]
    public async Task RegrasClassificacao_SemRegrasMostraEstadoVazio()
    {
        await using var contexto = CriarContexto(request =>
            Resposta(HttpStatusCode.OK, request.RequestUri!.AbsolutePath == "/api/categorias" ? CategoriasJson() : "[]"));

        var corte = contexto.Render<RegrasClassificacao>();

        corte.WaitForAssertion(() => corte.Find(".empty-state").TextContent.Should().Contain("Nenhuma regra"));
        corte.FindAll("tbody tr").Where(l => l.TextContent.Contains("Ativa")).Should().BeEmpty();
    }

    [Fact]
    public async Task RegrasClassificacao_RenderizaFormularioDeCriacao()
    {
        await using var contexto = CriarContexto(RespostaPadrao);

        var corte = contexto.Render<RegrasClassificacao>();

        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().Contain("Criar regra");
            corte.Markup.Should().Contain("Descrição");
            corte.Markup.Should().Contain("Categoria");
            corte.Markup.Should().Contain("Contexto");
            corte.Markup.Should().Contain("Pessoa");
            corte.Markup.Should().Contain("Prioridade");
        });
    }

    [Fact]
    public async Task RegrasClassificacao_CriarSemDescricaoMostraErroSemChamarPost()
    {
        await using var contexto = CriarContexto(RespostaPadrao);
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        await SelecionarCategoriaNovaAsync(corte, MercadoId);

        Botao(corte, "Criar regra").Click();

        corte.WaitForAssertion(() => corte.Find("[role=alert]").TextContent.Should().NotBeNullOrWhiteSpace());
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task RegrasClassificacao_CriarSemCategoriaMostraErroSemChamarPost()
    {
        await using var contexto = CriarContexto(RespostaPadrao);
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        corte.Find("input[type=text]").Input("padaria");

        Botao(corte, "Criar regra").Click();

        corte.WaitForAssertion(() => corte.Find("[role=alert]").TextContent.Should().NotBeNullOrWhiteSpace());
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task RegrasClassificacao_CriarEnviaPayloadCorretoERecarregaLista()
    {
        await using var contexto = CriarContexto(RespostaPadrao);
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        var getsAntes = handler.Requests.Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao");

        corte.Find("input[type=text]").Input("padaria");
        await SelecionarCategoriaNovaAsync(corte, MercadoId);
        corte.FindComponent<MudNumericField<int>>().Find("input").Change("7");
        await corte.InvokeAsync(() => Botao(corte, "Criar regra").Click());

        var pedido = handler.Requests.Should().ContainSingle(r =>
            r.Method == HttpMethod.Post && r.Path == "/api/regras-classificacao").Subject;
        using var corpo = JsonDocument.Parse(pedido.Body);
        var raiz = corpo.RootElement;
        raiz.GetProperty("descricaoCorrespondencia").GetString().Should().Be("padaria");
        raiz.GetProperty("categoriaId").GetGuid().Should().Be(MercadoId);
        EnumComoTexto<Contexto>(raiz.GetProperty("contexto")).Should().Be("Pessoal");
        EnumComoTexto<Pessoa>(raiz.GetProperty("pessoa")).Should().Be("Eu");
        raiz.GetProperty("prioridade").GetInt32().Should().Be(7);
        corte.WaitForAssertion(() => handler.Requests
            .Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao")
            .Should().BeGreaterThan(getsAntes));
    }

    [Fact]
    public async Task RegrasClassificacao_EditarInlineEnviaPutComTodosOsCamposIncluindoAtiva()
    {
        await using var contexto = CriarContexto(RespostaPadrao);
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        var getsAntes = handler.Requests.Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao");

        corte.FindAll("button").First(b => b.TextContent.Contains("Editar")).Click();
        corte.FindAll("input[type=text]").Last().Input("supermercado extra bom preco");
        await corte.InvokeAsync(() => Botao(corte, "Salvar").Click());

        var pedido = handler.Requests.Should().ContainSingle(r =>
            r.Method == HttpMethod.Put && r.Path == $"/api/regras-classificacao/{RegraAtivaId}").Subject;
        using var corpo = JsonDocument.Parse(pedido.Body);
        var raiz = corpo.RootElement;
        raiz.GetProperty("descricaoCorrespondencia").GetString().Should().Be("supermercado extra bom preco");
        raiz.GetProperty("categoriaId").GetGuid().Should().Be(MercadoId);
        EnumComoTexto<Contexto>(raiz.GetProperty("contexto")).Should().Be("Familiar");
        EnumComoTexto<Pessoa>(raiz.GetProperty("pessoa")).Should().Be("Conjuge");
        raiz.GetProperty("prioridade").GetInt32().Should().Be(10);
        raiz.GetProperty("ativa").GetBoolean().Should().BeTrue();
        corte.WaitForAssertion(() => handler.Requests
            .Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao")
            .Should().BeGreaterThan(getsAntes));
    }

    [Fact]
    public async Task RegrasClassificacao_DesativarEnviaPutParaEndpointERecarrega()
    {
        await using var contexto = CriarContexto(RespostaPadrao);
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        var getsAntes = handler.Requests.Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao");

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Desativar")).Click());

        handler.Requests.Should().ContainSingle(r =>
            r.Method == HttpMethod.Put && r.Path == $"/api/regras-classificacao/{RegraAtivaId}/desativar");
        corte.WaitForAssertion(() => handler.Requests
            .Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao")
            .Should().BeGreaterThan(getsAntes));
    }

    [Fact]
    public async Task RegrasClassificacao_DesativarSoApareceEmRegrasAtivas()
    {
        await using var contexto = CriarContexto(RespostaPadrao);

        var corte = contexto.Render<RegrasClassificacao>();

        corte.WaitForAssertion(() => corte.FindAll("tbody tr").Should().HaveCount(2));
        var linhas = corte.FindAll("tbody tr");
        linhas[0].QuerySelectorAll("button").Should().Contain(b => b.TextContent.Contains("Desativar"));
        linhas[1].QuerySelectorAll("button").Should().NotContain(b => b.TextContent.Contains("Desativar"));
    }

    [Fact]
    public async Task RegrasClassificacao_ReativarSoApareceEmRegrasInativas()
    {
        await using var contexto = CriarContexto(RespostaPadrao);

        var corte = contexto.Render<RegrasClassificacao>();

        corte.WaitForAssertion(() => corte.FindAll("tbody tr").Should().HaveCount(2));
        var linhas = corte.FindAll("tbody tr");
        linhas[0].QuerySelectorAll("button").Should().NotContain(b => b.TextContent.Contains("Reativar"));
        linhas[1].QuerySelectorAll("button").Should().Contain(b => b.TextContent.Contains("Reativar"));
        linhas[1].QuerySelectorAll("button").Should().NotContain(b => b.TextContent.Contains("Desativar"));
    }

    [Fact]
    public async Task RegrasClassificacao_ReativarEnviaPutMostraSnackbarERecarrega()
    {
        await using var contexto = CriarContexto(RespostaPadrao);
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("uber"));
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        var getsAntes = handler.Requests.Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao");

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Reativar")).Click());

        handler.Requests.Should().ContainSingle(r =>
            r.Method == HttpMethod.Put && r.Path == $"/api/regras-classificacao/{RegraInativaId}/reativar");
        corte.WaitForAssertion(() =>
        {
            handler.Requests.Count(r => r.Method == HttpMethod.Get && r.Path == "/api/regras-classificacao")
                .Should().BeGreaterThan(getsAntes);
            contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
                .Should().Contain(s => (s.Message ?? string.Empty).Contains("Regra reativada."));
        });
    }

    [Fact]
    public async Task RegrasClassificacao_FalhaAoReativarMostraMensagemDaApi()
    {
        await using var contexto = CriarContexto(request =>
            request.Method == HttpMethod.Put
                ? Resposta(HttpStatusCode.BadRequest, """{"errors":{"CategoriaId":["A categoria da regra está inativa."]}}""")
                : RespostaPadrao(request));
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("uber"));

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Reativar")).Click());

        corte.WaitForAssertion(() =>
        {
            var alerta = corte.Find("[role=alert]").TextContent;
            alerta.Should().Contain("Não foi possível reativar a regra");
            alerta.Should().Contain("A categoria da regra está inativa.");
        });
    }

    [Fact]
    public async Task RegrasClassificacao_AcaoFalhaDepoisAcaoBemSucedidaNaoMostraErroAntigo()
    {
        var puts = 0;
        await using var contexto = CriarContexto(request =>
        {
            if (request.Method == HttpMethod.Put && request.RequestUri!.AbsolutePath.EndsWith("/desativar"))
                return Interlocked.Increment(ref puts) == 1
                    ? Resposta(HttpStatusCode.InternalServerError, "")
                    : Resposta(HttpStatusCode.OK, "{}");
            return RespostaPadrao(request);
        });
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Desativar")).Click());
        corte.WaitForAssertion(() =>
            corte.Find("[role=alert]").TextContent.Should().Contain("Não foi possível desativar a regra"));

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Desativar")).Click());

        corte.WaitForAssertion(() => corte.FindAll("[role=alert]").Should().BeEmpty());
    }

    [Fact]
    public async Task RegrasClassificacao_RecargaComSucessoLimpaErroDeCargaAnterior()
    {
        var getsRegras = 0;
        await using var contexto = CriarContexto(request =>
        {
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/regras-classificacao"
                && Interlocked.Increment(ref getsRegras) == 2)
                return Resposta(HttpStatusCode.InternalServerError, "");
            return RespostaPadrao(request);
        });
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Desativar")).Click());
        corte.WaitForAssertion(() =>
            corte.Find("[role=alert]").TextContent.Should().Contain("Não foi possível carregar as regras."));

        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Desativar")).Click());

        corte.WaitForAssertion(() => corte.FindAll("[role=alert]").Should().BeEmpty());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "{\"errors\":{\"DescricaoCorrespondencia\":[\"Descrição inválida.\"]}}", "Descrição inválida.")]
    [InlineData(HttpStatusCode.NotFound, "{\"detail\":\"Categoria não encontrada.\"}", "Categoria não encontrada.")]
    [InlineData(HttpStatusCode.InternalServerError, "", "(HTTP 500).")]
    public async Task RegrasClassificacao_FalhaAoCriarExibeErroEmPainelDeAlerta(
        HttpStatusCode status, string corpoErro, string trechoEsperado)
    {
        await using var contexto = CriarContexto(request =>
            request.Method == HttpMethod.Post ? Resposta(status, corpoErro) : RespostaPadrao(request));
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        corte.Find("input[type=text]").Input("padaria");
        await SelecionarCategoriaNovaAsync(corte, MercadoId);

        await corte.InvokeAsync(() => Botao(corte, "Criar regra").Click());

        corte.WaitForAssertion(() =>
            corte.Find("[role=alert]").TextContent.Should().Contain(trechoEsperado));
    }

    [Fact]
    public async Task RegrasClassificacao_Erro400EmArrayMostraFormatoUnico()
    {
        await using var contexto = CriarContexto(request =>
            request.Method == HttpMethod.Post
                ? Resposta(HttpStatusCode.BadRequest, """{"errors":[{"name":"descricaoCorrespondencia","reason":"A descrição é obrigatória"}]}""")
                : RespostaPadrao(request));
        var corte = contexto.Render<RegrasClassificacao>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("supermercado extra"));
        corte.Find("input[type=text]").Input("padaria");
        await SelecionarCategoriaNovaAsync(corte, MercadoId);

        await corte.InvokeAsync(() => Botao(corte, "Criar regra").Click());

        corte.WaitForAssertion(() =>
            corte.Find("[role=alert]").TextContent.Trim()
                .Should().Be("Não foi possível salvar a regra. A descrição é obrigatória."));
    }

    [Fact]
    public async Task MainLayout_ContemLinkParaRegrasDeClassificacao()
    {
        await using var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();

        var corte = contexto.Render<Financeiro.Api.Components.Layout.MainLayout>(p =>
            p.Add(l => l.Body, (RenderFragment)(b => { })));

        var link = corte.FindAll("a").SingleOrDefault(a => a.GetAttribute("href") == "/regras-classificacao");
        link.Should().NotBeNull();
        link!.TextContent.Should().Contain("Regras de classificação");
    }

    private static async Task SelecionarCategoriaNovaAsync(IRenderedComponent<RegrasClassificacao> corte, Guid categoriaId)
    {
        var select = corte.FindComponent<MudSelect<Guid?>>();
        await corte.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(categoriaId));
    }

    private static string EnumComoTexto<TEnum>(JsonElement elemento) where TEnum : struct, Enum =>
        elemento.ValueKind == JsonValueKind.String
            ? elemento.GetString()!
            : Enum.GetName((TEnum)Enum.ToObject(typeof(TEnum), elemento.GetInt32()))!;

    private static HttpResponseMessage RespostaPadrao(HttpRequestMessage request)
    {
        var caminho = request.RequestUri!.AbsolutePath;
        if (request.Method == HttpMethod.Get)
            return Resposta(HttpStatusCode.OK, caminho == "/api/categorias" ? CategoriasJson() : RegrasJson());
        return Resposta(HttpStatusCode.OK, "{}");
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
        corte.FindAll("button").Single(b => b.TextContent.Contains(texto, StringComparison.Ordinal));

    // Enums sem JsonStringEnumConverter na API: serializados como numero (Familiar=2, Conjuge=2, Pessoal=1, Eu=1, Outro=7/4).
    private static string RegrasJson() => $$"""
        [
          {"id":"{{RegraAtivaId}}","descricaoCorrespondenciaNormalizada":"supermercado extra","categoriaId":"{{MercadoId}}","categoriaNome":"Alimentação","contexto":2,"pessoa":2,"prioridade":10,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z","atualizadaEm":"2026-01-01T00:00:00Z"},
          {"id":"{{RegraInativaId}}","descricaoCorrespondenciaNormalizada":"uber","categoriaId":"{{TransporteId}}","categoriaNome":"Transporte","contexto":1,"pessoa":1,"prioridade":5,"ativa":false,"criadaEm":"2026-01-02T00:00:00Z","atualizadaEm":"2026-01-02T00:00:00Z"}
        ]
        """;

    private static string CategoriasJson() => $$"""
        [
          {"id":"{{MercadoId}}","nome":"Alimentação","categoriaPaiId":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
          {"id":"{{TransporteId}}","nome":"Transporte","categoriaPaiId":null,"ativa":true,"criadaEm":"2026-01-03T00:00:00Z"}
        ]
        """;

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
