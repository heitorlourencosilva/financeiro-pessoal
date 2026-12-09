using System.Net;
using System.Text;
using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class EditarTransacaoBlazorTests
{
    private const string TransacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
    private const string OutraId = "c78ef6f8-d104-497b-bdc2-68ae71704595";
    private const string ContaCarteiraId = "123a655b-0741-44b2-96a1-08214711bf8a";
    private const string ContaBancoId = "223a655b-0741-44b2-96a1-08214711bf8b";
    private const string AriaEditar = "[aria-label='Editar transação']";

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BunitContext, IRenderedComponent<MudPopoverProvider>> Provedores = new();

    // ---------- Carregamento (critério 1) ----------

    [Fact]
    public async Task Carrega_ConsultaTransacaoPorIdEPreencheFormulario()
    {
        await using var contexto = CriarContexto(Padrao);
        var corte = RenderizarPagina(contexto);

        AguardarFormulario(corte);
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>().Requests
            .Should().Contain(r => r.Method == HttpMethod.Get && r.Path == $"/api/transacoes/{TransacaoId}");
        ValorInput(corte, "Descrição").Should().Be("MERCADO XYZ 123", "deve usar a descrição original, não a normalizada");
        ValorInput(corte, "Data").Should().Be("2026-11-20");
        ValorInput(corte, "Valor")!.Replace(',', '.').Should().Contain("45.9");
        ValorInput(corte, "Natureza").Should().Be("Despesa");
        ValorInput(corte, "Conta").Should().Be("Carteira");
        ValorInput(corte, "Contexto").Should().Be("Familiar");
        ValorInput(corte, "Pessoa").Should().Be("Conjuge");
        ValorInput(corte, "Observação").Should().Be("obs original");
    }

    // ---------- Salvar (critério 2) ----------

    [Fact]
    public async Task Salvar_SemAlteracoesEnviaPutComTodosOsCamposENavegaParaListagem()
    {
        await using var contexto = CriarContexto(Padrao);
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => BotaoSalvar(corte).Click());

        var put = AguardarPut(contexto);
        put.Path.Should().Be($"/api/transacoes/{TransacaoId}");
        using var json = JsonDocument.Parse(put.Body);
        var raiz = json.RootElement;
        raiz.GetProperty("data").GetString().Should().Be("2026-11-20");
        raiz.GetProperty("descricao").GetString().Should().Be("MERCADO XYZ 123");
        raiz.GetProperty("valor").GetDecimal().Should().Be(45.90m);
        EnumComo(raiz.GetProperty("natureza"), "Despesa", 2).Should().BeTrue();
        raiz.GetProperty("contaId").GetGuid().Should().Be(Guid.Parse(ContaCarteiraId));
        EnumComo(raiz.GetProperty("contexto"), "Familiar", 2).Should().BeTrue();
        EnumComo(raiz.GetProperty("pessoa"), "Conjuge", 2).Should().BeTrue();
        raiz.GetProperty("observacao").GetString().Should().Be("obs original");
        raiz.TryGetProperty("categoriaId", out _).Should().BeFalse("a categoria não faz parte da edição");
        corte.WaitForAssertion(() => Navegacao(contexto).Uri.Should().EndWith("/transacoes"));
    }

    [Fact]
    public async Task Salvar_EnviaValoresAlteradosPeloUsuario()
    {
        await using var contexto = CriarContexto(Padrao);
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        await Digitar(corte, "Descrição", "MERCADO EDITADO");
        await Digitar(corte, "Data", "2026-10-05");
        await Digitar(corte, "Valor", "99,90");
        await Digitar(corte, "Observação", "nova obs");
        await EscolherNoSelect(corte, contexto, "Natureza", "Receita");
        await EscolherNoSelect(corte, contexto, "Conta", "Banco");
        await EscolherNoSelect(corte, contexto, "Contexto", "Blog");
        await EscolherNoSelect(corte, contexto, "Pessoa", "Filho");
        await corte.InvokeAsync(() => BotaoSalvar(corte).Click());

        var put = AguardarPut(contexto);
        using var json = JsonDocument.Parse(put.Body);
        var raiz = json.RootElement;
        raiz.GetProperty("descricao").GetString().Should().Be("MERCADO EDITADO");
        raiz.GetProperty("data").GetString().Should().Be("2026-10-05");
        raiz.GetProperty("valor").GetDecimal().Should().Be(99.90m);
        raiz.GetProperty("observacao").GetString().Should().Be("nova obs");
        EnumComo(raiz.GetProperty("natureza"), "Receita", 1).Should().BeTrue();
        raiz.GetProperty("contaId").GetGuid().Should().Be(Guid.Parse(ContaBancoId));
        EnumComo(raiz.GetProperty("contexto"), "Blog", 4).Should().BeTrue();
        EnumComo(raiz.GetProperty("pessoa"), "Filho", 3).Should().BeTrue();
        corte.WaitForAssertion(() => Navegacao(contexto).Uri.Should().EndWith("/transacoes"));
    }

    // ---------- Não encontrada (critério 3) ----------

    [Fact]
    public async Task NaoEncontrada_MostraAlertaENaoMostraFormulario()
    {
        await using var contexto = CriarContexto(request =>
            request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == $"/api/transacoes/{TransacaoId}"
                ? Resposta(HttpStatusCode.NotFound, """{"statusCode":404,"message":"Not Found"}""")
                : Padrao(request));
        var corte = RenderizarPagina(contexto);

        corte.WaitForAssertion(() =>
            corte.Find("[role='alert']").TextContent.ToLowerInvariant().Should().Contain("não encontrada"));
        corte.Markup.Should().NotContain("Salvar alterações");
        corte.FindAll("input").Should().BeEmpty("o formulário não deve ser exibido");
    }

    // ---------- Erros do PUT (critério 4) ----------

    [Fact]
    public async Task Salvar_Erro400MostraMensagemDeValidacaoEPermaneceNaPagina()
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Put
            ? Resposta(HttpStatusCode.BadRequest,
                """{"statusCode":400,"message":"One or more errors occurred!","errors":{"descricao":["Descrição muito longa."]}}""")
            : Padrao(request));
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => BotaoSalvar(corte).Click());

        corte.WaitForAssertion(() =>
            corte.Find("[role='alert']").TextContent.Should().Contain("Descrição muito longa."));
        PermaneceNaPagina(contexto, corte);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Salvar_Erro404Ou500MostraAlertaEPermaneceNaPagina(HttpStatusCode status)
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Put
            ? Resposta(status, """{"detail":"falhou"}""")
            : Padrao(request));
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => BotaoSalvar(corte).Click());

        corte.WaitForAssertion(() =>
            corte.Find("[role='alert']").TextContent.Trim().Should().NotBeEmpty());
        PermaneceNaPagina(contexto, corte);
    }

    // ---------- Validação local (critério 5; espelha NovaTransacao) ----------

    [Fact]
    public async Task Validacao_DescricaoVaziaNaoEnviaPutEMostraAlerta()
    {
        await using var contexto = CriarContexto(Padrao);
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        await Digitar(corte, "Descrição", "   ");
        await corte.InvokeAsync(() => BotaoSalvar(corte).Click());

        corte.WaitForAssertion(() => corte.Find("[role='alert']").TextContent.Should().Contain("descrição"));
        NaoHouvePut(contexto);
        PermaneceNaPagina(contexto, corte);
    }

    [Fact]
    public async Task Validacao_DataVaziaNaoEnviaPutEMostraAlerta()
    {
        await using var contexto = CriarContexto(Padrao);
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        await Digitar(corte, "Data", "");
        await corte.InvokeAsync(() => BotaoSalvar(corte).Click());

        corte.WaitForAssertion(() => corte.Find("[role='alert']").TextContent.ToLowerInvariant().Should().Contain("data"));
        NaoHouvePut(contexto);
    }

    // ---------- Cancelar (critério 6) ----------

    [Fact]
    public async Task Cancelar_VoltaParaListagemSemEnviarPut()
    {
        await using var contexto = CriarContexto(Padrao);
        var corte = RenderizarPagina(contexto);
        AguardarFormulario(corte);

        var cancelar = corte.FindAll("a,button").Single(e => e.TextContent.Trim() == "Cancelar");
        if (cancelar.GetAttribute("href") is { } href)
            href.Should().Be("/transacoes");
        else
        {
            await corte.InvokeAsync(() => cancelar.Click());
            Navegacao(contexto).Uri.Should().EndWith("/transacoes");
        }
        NaoHouvePut(contexto);
    }

    // ---------- Listagem (critério 7) ----------

    [Fact]
    public async Task Listagem_CadaLinhaTemAcaoEditarQueLevaParaEdicao()
    {
        await using var contexto = CriarContexto(_ => Resposta(HttpStatusCode.OK, ListaJson()));
        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() => corte.FindAll(AriaEditar).Should().HaveCount(2));
        var primeira = corte.FindAll(AriaEditar)[0];
        if (primeira.GetAttribute("href") is { } href)
        {
            href.Should().Be($"/transacoes/{TransacaoId}/editar");
            corte.FindAll(AriaEditar)[1].GetAttribute("href").Should().Be($"/transacoes/{OutraId}/editar");
        }
        else
        {
            await corte.InvokeAsync(() => primeira.Click());
            Navegacao(contexto).Uri.Should().EndWith($"/transacoes/{TransacaoId}/editar");
        }
    }

    // ---------- Helpers ----------

    private static HttpResponseMessage Padrao(HttpRequestMessage request)
    {
        var caminho = request.RequestUri!.AbsolutePath;
        if (request.Method == HttpMethod.Get && caminho == $"/api/transacoes/{TransacaoId}")
            return Resposta(HttpStatusCode.OK, TransacaoJson());
        if (request.Method == HttpMethod.Get && caminho == "/api/contas")
            return Resposta(HttpStatusCode.OK, ContasJson());
        if (request.Method == HttpMethod.Put)
            return Resposta(HttpStatusCode.OK, TransacaoJson());
        return Resposta(HttpStatusCode.OK, "[]");
    }

    private static IRenderedComponent<EditarTransacao> RenderizarPagina(BunitContext contexto) =>
        contexto.Render<EditarTransacao>(p => p.Add(x => x.Id, Guid.Parse(TransacaoId)));

    private static void AguardarFormulario(IRenderedComponent<EditarTransacao> corte) =>
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Salvar alterações"));

    private static IElement BotaoSalvar(IRenderedComponent<EditarTransacao> corte) =>
        corte.FindAll("button").Single(b => b.TextContent.Trim() == "Salvar alterações");

    private static IElement? CampoPorRotulo(IRenderedComponent<EditarTransacao> corte, string rotulo) =>
        corte.FindAll("label").FirstOrDefault(l => l.TextContent.Trim() == rotulo)
            ?.Closest(".mud-input-control")?.QuerySelector("input,textarea");

    private static string? ValorInput(IRenderedComponent<EditarTransacao> corte, string rotulo)
    {
        var campo = CampoPorRotulo(corte, rotulo);
        campo.Should().NotBeNull($"deve existir o campo '{rotulo}'");
        return campo!.GetAttribute("value") ?? campo.TextContent;
    }

    private static async Task Digitar(IRenderedComponent<EditarTransacao> corte, string rotulo, string valor)
    {
        var campo = CampoPorRotulo(corte, rotulo);
        campo.Should().NotBeNull($"deve existir o campo '{rotulo}'");
        // Os campos de texto/numérico usam Immediate="true": só existe o evento oninput.
        await corte.InvokeAsync(() => campo!.Input(valor));
    }

    private static async Task EscolherNoSelect(
        IRenderedComponent<EditarTransacao> corte, BunitContext contexto, string rotulo, string opcao)
    {
        var provedor = Provedores.GetValue(contexto, _ => throw new InvalidOperationException());
        var label = corte.FindAll("label").First(l => l.TextContent.Trim() == rotulo);
        await corte.InvokeAsync(() => label.Closest(".mud-input-control")!.MouseDown());
        provedor.WaitForAssertion(() => provedor.FindAll(".mud-list-item").Should().NotBeEmpty());
        await provedor.InvokeAsync(() => provedor.FindAll(".mud-list-item")
            .First(i => i.TextContent.Trim() == opcao).Click());
    }

    private static RecordedRequest AguardarPut(BunitContext contexto)
    {
        RecordedRequest? put = null;
        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        SpinWait.SpinUntil(() => (put = handler.Requests.FirstOrDefault(r => r.Method == HttpMethod.Put)) is not null,
            TimeSpan.FromSeconds(5));
        put.Should().NotBeNull("o usuário clicou em Salvar alterações");
        return put!;
    }

    private static void NaoHouvePut(BunitContext contexto) =>
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Put);

    private static void PermaneceNaPagina(BunitContext contexto, IRenderedComponent<EditarTransacao> corte)
    {
        new Uri(Navegacao(contexto).Uri).AbsolutePath.Should().NotBe("/transacoes");
        corte.Markup.Should().Contain("Salvar alterações");
    }

    private static NavigationManager Navegacao(BunitContext contexto) =>
        contexto.Services.GetRequiredService<NavigationManager>();

    private static bool EnumComo(JsonElement valor, string nome, int numero) =>
        valor.ValueKind == JsonValueKind.Number ? valor.GetInt32() == numero : valor.GetString() == nome;

    private static string TransacaoJson() => $$"""
        {"id":"{{TransacaoId}}","data":"2026-11-20","descricao":"MERCADO XYZ 123","descricaoNormalizada":"mercado",
         "valor":45.90,"moeda":"BRL","natureza":2,"contaId":"{{ContaCarteiraId}}",
         "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":2,"pessoa":2,
         "classificada":false,"observacao":"obs original","importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
        """;

    private static string ContasJson() => $$"""
        [{"id":"{{ContaCarteiraId}}","nome":"Carteira","tipo":1,"instituicao":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
         {"id":"{{ContaBancoId}}","nome":"Banco","tipo":2,"instituicao":"X","ativa":true,"criadaEm":"2026-01-01T00:00:00Z"}]
        """;

    private static string ListaJson()
    {
        string Item(string id, string desc) => $$"""
            {"id":"{{id}}","data":"2026-11-20","descricao":"{{desc}}","descricaoNormalizada":"{{desc}}",
             "valor":12.5,"moeda":"BRL","natureza":2,"contaId":"{{ContaCarteiraId}}",
             "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,
             "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
            """;
        return "[" + Item(TransacaoId, "mercado") + "," + Item(OutraId, "padaria") + "]";
    }

    private static BunitContext CriarContexto(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && (caminho == "/api/categorias" || caminho == "/api/tags"))
                return Resposta(HttpStatusCode.OK, "[]");
            return responder(request);
        }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        Provedores.Add(contexto, contexto.Render<MudPopoverProvider>());
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
