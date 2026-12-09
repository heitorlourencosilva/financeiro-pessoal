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

public sealed class SugestaoClassificacaoBlazorTests
{
    private const string TransacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
    private const string OutraId = "c78ef6f8-d104-497b-bdc2-68ae71704595";
    private const string CategoriaMercadoId = "11111111-1111-1111-1111-111111111111";
    private const string CategoriaLazerId = "22222222-2222-2222-2222-222222222222";
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BunitContext, IRenderedComponent<MudPopoverProvider>> Provedores = new();

    private const string AvisoRegra = "Sugestão da regra automática";
    private const string AvisoHistorico = "Sugestão pelo histórico";

    private static string SugestaoMercado(string origem) => $$"""
        {"temSugestao":true,"categoriaId":"{{CategoriaMercadoId}}","categoriaNome":"Mercado",
         "contexto":2,"pessoa":2,"origem":"{{origem}}","regraId":null}
        """;

    private const string SemSugestao =
        """{"temSugestao":false,"categoriaId":null,"categoriaNome":null,"contexto":null,"pessoa":null,"origem":null,"regraId":null}""";

    [Fact]
    public async Task Classificar_BuscaSugestaoDaTransacaoSelecionada()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SemSugestao));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() => contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().Contain(r => r.Method == HttpMethod.Get
                && r.Path == $"/api/transacoes/{TransacaoId}/sugestao-classificacao"));
    }

    [Fact]
    public async Task ComSugestao_PreencheCategoriaContextoEPessoa()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SugestaoMercado("RegraAutomatica")));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() =>
        {
            ValorSelect(corte, "Categoria").Should().Be("Mercado");
            ValorSelect(corte, "Contexto").Should().Be("Familiar");
            ValorSelect(corte, "Pessoa").Should().Be("Cônjuge");
        });
    }

    [Theory]
    [InlineData("RegraAutomatica", AvisoRegra, AvisoHistorico)]
    [InlineData("Historico", AvisoHistorico, AvisoRegra)]
    public async Task ComSugestao_MostraAvisoComAOrigem(string origem, string esperado, string naoEsperado)
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SugestaoMercado(origem)));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().Contain(esperado);
            corte.Markup.Should().NotContain(naoEsperado);
        });
    }

    [Fact]
    public async Task AbrirPainel_NaoEnviaPutClassificar()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SugestaoMercado("Historico")));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);
        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoHistorico));

        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Put);
    }

    [Fact]
    public async Task Salvar_EnviaValoresSugeridos()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SugestaoMercado("RegraAutomatica")));
        var corte = await AbrirRevisaoAsync(contexto);
        await Classificar(corte, 0);
        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoRegra));

        await Salvar(corte);

        var put = PutClassificar(contexto);
        put.Path.Should().Be($"/api/transacoes/{TransacaoId}/classificar");
        var corpo = JsonDocument.Parse(put.Body).RootElement;
        corpo.GetProperty("categoriaId").GetGuid().Should().Be(Guid.Parse(CategoriaMercadoId));
        EnumComo(corpo.GetProperty("contexto"), "Familiar", 2).Should().BeTrue();
        EnumComo(corpo.GetProperty("pessoa"), "Conjuge", 2).Should().BeTrue();
    }

    [Fact]
    public async Task Salvar_EnviaValoresAlteradosPeloUsuario()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SugestaoMercado("Historico")));
        var corte = await AbrirRevisaoAsync(contexto);
        await Classificar(corte, 0);
        corte.WaitForAssertion(() => ValorSelect(corte, "Categoria").Should().Be("Mercado"));

        await EscolherNoSelect(corte, contexto, "Categoria", "Lazer");
        await Salvar(corte);

        var corpo = JsonDocument.Parse(PutClassificar(contexto).Body).RootElement;
        corpo.GetProperty("categoriaId").GetGuid().Should().Be(Guid.Parse(CategoriaLazerId));
    }

    [Fact]
    public async Task SemSugestao_MantemCamposVaziosESemAviso()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, SemSugestao));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Salvar classificação"));
        ValorSelect(corte, "Categoria").Should().BeNullOrEmpty();
        corte.Markup.Should().NotContain(AvisoRegra).And.NotContain(AvisoHistorico);
        corte.Markup.Should().NotContain("Sugestão");
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task FalhaNaSugestao_AbrePainelSemSugestaoESemErroBloqueante(HttpStatusCode status)
    {
        await using var contexto = CriarContexto(_ => Resposta(status, """{"detail":"falhou"}"""));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() =>
        {
            contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
                .Requests.Should().Contain(r => r.Path.EndsWith("/sugestao-classificacao"));
            corte.Markup.Should().Contain("Salvar classificação");
        });
        corte.FindAll("[role='alert']").Should().BeEmpty();
        corte.Markup.Should().NotContain("Sugestão");
        ValorSelect(corte, "Categoria").Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task SelecionarOutraTransacao_NaoPersisteSugestaoAnterior()
    {
        await using var contexto = CriarContexto(request => request.RequestUri!.AbsolutePath.Contains(TransacaoId)
            ? Resposta(HttpStatusCode.OK, SugestaoMercado("RegraAutomatica"))
            : Resposta(HttpStatusCode.OK, SemSugestao));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);
        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().Contain(AvisoRegra);
            ValorSelect(corte, "Categoria").Should().Be("Mercado");
        });

        await Classificar(corte, 1);

        corte.WaitForAssertion(() =>
        {
            contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
                .Requests.Should().Contain(r => r.Path == $"/api/transacoes/{OutraId}/sugestao-classificacao");
            corte.Markup.Should().NotContain(AvisoRegra);
            ValorSelect(corte, "Categoria").Should().BeNullOrEmpty();
        });
    }

    [Fact]
    public async Task SelecionarOutraTransacao_AvisoRefleteNovaOrigem()
    {
        await using var contexto = CriarContexto(request => request.RequestUri!.AbsolutePath.Contains(TransacaoId)
            ? Resposta(HttpStatusCode.OK, SugestaoMercado("RegraAutomatica"))
            : Resposta(HttpStatusCode.OK, SugestaoMercado("Historico")));
        var corte = await AbrirRevisaoAsync(contexto);

        await Classificar(corte, 0);
        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoRegra));
        await Classificar(corte, 1);

        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().Contain(AvisoHistorico);
            corte.Markup.Should().NotContain(AvisoRegra);
        });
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

    private static RecordedRequest PutClassificar(BunitContext contexto)
    {
        RecordedRequest? put = null;
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        SpinWait.SpinUntil(() => (put = handler.Requests.FirstOrDefault(r =>
            r.Method == HttpMethod.Put && r.Path.EndsWith("/classificar"))) is not null, TimeSpan.FromSeconds(5));
        put.Should().NotBeNull("o usuário clicou em Salvar classificação");
        return put!;
    }

    private static bool EnumComo(JsonElement valor, string nome, int numero) =>
        valor.ValueKind == JsonValueKind.Number ? valor.GetInt32() == numero : valor.GetString() == nome;

    // MudSelect renderiza o texto escolhido em um input readonly; o rótulo fica no label irmão.
    private static string? ValorSelect(IRenderedComponent<RevisaoTransacoes> corte, string rotulo)
    {
        var label = corte.FindAll("label").FirstOrDefault(l => l.TextContent.Trim() == rotulo);
        var raiz = label?.Closest(".mud-input-control");
        return raiz?.QuerySelector("input")?.GetAttribute("value");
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
        string Item(string id, string desc) => $$"""
            {"id":"{{id}}","data":"2026-11-20","descricao":"{{desc}}","descricaoNormalizada":"{{desc}}",
             "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
             "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,
             "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
            """;
        return "[" + Item(TransacaoId, "mercado") + "," + Item(OutraId, "padaria") + "]";
    }

    private static string CategoriasJson() => $$"""
        [{"id":"{{CategoriaMercadoId}}","nome":"Mercado","categoriaPaiId":null},
         {"id":"{{CategoriaLazerId}}","nome":"Lazer","categoriaPaiId":null}]
        """;

    private static BunitContext CriarContexto(Func<HttpRequestMessage, HttpResponseMessage> sugestao)
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get)
            {
                if (caminho == "/api/categorias") return Resposta(HttpStatusCode.OK, CategoriasJson());
                if (caminho == "/api/tags") return Resposta(HttpStatusCode.OK, "[]");
                if (caminho == "/api/transacoes/pendentes") return Resposta(HttpStatusCode.OK, ListaJson());
                if (caminho.EndsWith("/sugestao-classificacao")) return sugestao(request);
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
