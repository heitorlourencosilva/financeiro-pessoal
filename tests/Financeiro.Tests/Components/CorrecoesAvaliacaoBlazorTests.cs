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

/// <summary>
/// Reproduz três bugs da rodada de avaliação: valor com Immediate em EditarTransacao,
/// sugestão sobrescrevendo escolha do usuário em RevisaoTransacoes e conta inativa em EditarTransacao.
/// </summary>
public sealed class CorrecoesAvaliacaoBlazorTests
{
    private const string TransacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
    private const string OutraId = "c78ef6f8-d104-497b-bdc2-68ae71704595";
    private const string ContaCarteiraId = "123a655b-0741-44b2-96a1-08214711bf8a";
    private const string ContaInativaId = "223a655b-0741-44b2-96a1-08214711bf8b";
    private const string OutraInativaId = "323a655b-0741-44b2-96a1-08214711bf8c";
    private const string CategoriaMercadoId = "11111111-1111-1111-1111-111111111111";
    private const string CategoriaLazerId = "22222222-2222-2222-2222-222222222222";
    private const string AvisoRegra = "Sugestão da regra automática";

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BunitContext, IRenderedComponent<MudPopoverProvider>> Provedores = new();

    // ---------- Bug 1: Valor em EditarTransacao ----------

    [Fact]
    public async Task Editar_ApagarValorNaoViraZeroVirgulaZeroUmEnquantoDigita()
    {
        await using var contexto = CriarContextoEdicao(contaAtual: ContaCarteiraId, contaAtualAtiva: true);
        var corte = RenderizarEdicao(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => CampoEdicao(corte, "Valor").Input(""));

        corte.Render();
        // No navegador real o campo fica vazio; o bUnit coage Input("") para 0 em decimal não anulável ("0,00").
        // O que não pode acontecer é forçar o mínimo "0,01".
        (CampoEdicao(corte, "Valor").GetAttribute("value") ?? "").Should().BeOneOf(new[] { "", "0,00" },
            "apagar o campo não pode forçar o mínimo enquanto o usuário digita");
    }

    [Fact]
    public async Task Editar_ApagarValorESalvarMostraErroENaoEnviaPut()
    {
        await using var contexto = CriarContextoEdicao(contaAtual: ContaCarteiraId, contaAtualAtiva: true);
        var corte = RenderizarEdicao(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => CampoEdicao(corte, "Valor").Input(""));
        await corte.InvokeAsync(() => corte.FindAll("button").Single(b => b.TextContent.Trim() == "Salvar alterações").Click());

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("O valor deve ser maior que zero"));
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>().Requests
            .Should().NotContain(r => r.Method == HttpMethod.Put);
    }

    [Fact]
    public async Task Editar_ApagarEDigitarValorEnviaPutComValorDigitado()
    {
        await using var contexto = CriarContextoEdicao(contaAtual: ContaCarteiraId, contaAtualAtiva: true);
        var corte = RenderizarEdicao(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => CampoEdicao(corte, "Valor").Input(""));
        await corte.InvokeAsync(() => CampoEdicao(corte, "Valor").Input("1234,5"));
        await corte.InvokeAsync(() => corte.FindAll("button").Single(b => b.TextContent.Trim() == "Salvar alterações").Click());

        using var json = JsonDocument.Parse(AguardarPut(contexto).Body);
        json.RootElement.GetProperty("valor").GetDecimal().Should().Be(1234.5m);
    }

    // ---------- Bug 3: conta inativa em EditarTransacao ----------

    [Fact]
    public async Task Editar_ContaAtualInativaApareceComoOpcaoMarcadaInativa()
    {
        await using var contexto = CriarContextoEdicao(contaAtual: ContaInativaId, contaAtualAtiva: false);
        var corte = RenderizarEdicao(contexto);
        AguardarFormulario(corte);

        var provedor = await AbrirSelectEdicao(corte, contexto, "Conta");

        var itens = provedor.FindAll(".mud-list-item").Select(i => i.TextContent.Trim()).ToArray();
        itens.Should().Contain("Antiga (inativa)");
        itens.Should().Contain("Carteira");
        itens.Should().NotContain(i => i.Contains("Outra antiga"), "contas inativas que não são a atual não aparecem");
    }

    [Fact]
    public async Task Editar_ContaAtualInativaSalvarSemTrocarMantemContaId()
    {
        await using var contexto = CriarContextoEdicao(contaAtual: ContaInativaId, contaAtualAtiva: false);
        var corte = RenderizarEdicao(contexto);
        AguardarFormulario(corte);

        await corte.InvokeAsync(() => corte.FindAll("button").Single(b => b.TextContent.Trim() == "Salvar alterações").Click());

        using var json = JsonDocument.Parse(AguardarPut(contexto).Body);
        json.RootElement.GetProperty("contaId").GetGuid().Should().Be(Guid.Parse(ContaInativaId));
    }

    // ---------- Bug 2: sugestão não sobrescreve escolha do usuário ----------

    [Fact]
    public async Task Revisao_SugestaoTardiaNaoSobrescreveCategoriaEscolhidaPeloUsuario()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var contexto = CriarContextoRevisao(gate.Task);
        var corte = AbrirRevisao(contexto);

        await Classificar(corte);
        await EscolherNoSelectRevisao(corte, contexto, "Categoria", "Lazer");
        gate.SetResult(true);

        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoRegra));
        ValorSelectRevisao(corte, "Categoria").Should().Be("Lazer");
        ValorSelectRevisao(corte, "Contexto").Should().Be("Familiar", "campo não tocado recebe a sugestão");
        ValorSelectRevisao(corte, "Pessoa").Should().Be("Cônjuge", "campo não tocado recebe a sugestão");
    }

    [Fact]
    public async Task Revisao_SugestaoTardiaNaoSobrescreveContextoEscolhidoPeloUsuario()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var contexto = CriarContextoRevisao(gate.Task);
        var corte = AbrirRevisao(contexto);

        await Classificar(corte);
        await EscolherNoSelectRevisao(corte, contexto, "Contexto", "Blog");
        gate.SetResult(true);

        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoRegra));
        ValorSelectRevisao(corte, "Contexto").Should().Be("Blog");
        ValorSelectRevisao(corte, "Categoria").Should().Be("Mercado");
        ValorSelectRevisao(corte, "Pessoa").Should().Be("Cônjuge");
    }

    [Fact]
    public async Task Revisao_UsuarioTocouEmTodosOsCamposNaoMostraAvisoDeSugestao()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var contexto = CriarContextoRevisao(gate.Task);
        var corte = AbrirRevisao(contexto);

        await Classificar(corte);
        await EscolherNoSelectRevisao(corte, contexto, "Categoria", "Lazer");
        await EscolherNoSelectRevisao(corte, contexto, "Contexto", "Blog");
        await EscolherNoSelectRevisao(corte, contexto, "Pessoa", "Filho");
        gate.SetResult(true);

        corte.WaitForAssertion(() => RequisicaoDeSugestaoConcluida(contexto).Should().BeTrue());
        await AguardarRenderAssentar(corte);
        corte.Markup.Should().NotContain("Sugestão", "nenhum campo foi preenchido pela sugestão");
        ValorSelectRevisao(corte, "Categoria").Should().Be("Lazer");
        ValorSelectRevisao(corte, "Contexto").Should().Be("Blog");
        ValorSelectRevisao(corte, "Pessoa").Should().Be("Filho");
    }

    [Fact]
    public async Task Revisao_SemInteracaoDoUsuarioSugestaoPreencheTudo()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var contexto = CriarContextoRevisao(gate.Task);
        var corte = AbrirRevisao(contexto);

        await Classificar(corte);
        gate.SetResult(true);

        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().Contain(AvisoRegra);
            ValorSelectRevisao(corte, "Categoria").Should().Be("Mercado");
            ValorSelectRevisao(corte, "Contexto").Should().Be("Familiar");
            ValorSelectRevisao(corte, "Pessoa").Should().Be("Cônjuge");
        });
    }

    [Fact]
    public async Task Revisao_RespostaAntigaDeSelecaoRepetidaNaoSobrescreveEscolhaDoUsuario()
    {
        var gates = new[] { NovoGate(), NovoGate() };
        await using var contexto = CriarContextoRevisaoSequencial((_, chamada) => gates[chamada].Task, duasTransacoes: false);
        var corte = AbrirRevisao(contexto);

        await ClassificarLinha(corte, 0);
        await ClassificarLinha(corte, 0);
        await EscolherNoSelectRevisao(corte, contexto, "Categoria", "Lazer");
        var contextoAntes = ValorSelectRevisao(corte, "Contexto");
        var pessoaAntes = ValorSelectRevisao(corte, "Pessoa");

        gates[0].SetResult(true);
        corte.WaitForAssertion(() => contexto.Services.GetRequiredService<GatedHandler>().Concluidas.Should().Be(1));
        await AguardarRenderAssentar(corte);

        ValorSelectRevisao(corte, "Categoria").Should().Be("Lazer", "o usuário escolheu a categoria");
        corte.Markup.Should().NotContain(AvisoRegra, "a resposta da primeira seleção é antiga e deve ser descartada");
        ValorSelectRevisao(corte, "Contexto").Should().Be(contextoAntes, "resposta antiga não pode preencher campos");
        ValorSelectRevisao(corte, "Pessoa").Should().Be(pessoaAntes, "resposta antiga não pode preencher campos");

        gates[1].SetResult(true);
        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoRegra));
        ValorSelectRevisao(corte, "Categoria").Should().Be("Lazer");
        ValorSelectRevisao(corte, "Contexto").Should().Be("Familiar", "a resposta atual preenche o campo não tocado");
    }

    [Fact]
    public async Task Revisao_SugestaoDeTransacaoAnteriorNaoChegaAoPainelDaNovaSelecao()
    {
        var gateA = NovoGate();
        var gateB = NovoGate();
        await using var contexto = CriarContextoRevisaoSequencial(
            (id, _) => id == TransacaoId ? gateA.Task : gateB.Task, duasTransacoes: true);
        var corte = AbrirRevisao(contexto);

        await ClassificarLinha(corte, 0);
        await ClassificarLinha(corte, 1);

        gateB.SetResult(true);
        corte.WaitForAssertion(() => ValorSelectRevisao(corte, "Categoria").Should().Be("Lazer"));

        gateA.SetResult(true);
        corte.WaitForAssertion(() => contexto.Services.GetRequiredService<GatedHandler>().Concluidas.Should().Be(2));
        await AguardarRenderAssentar(corte);

        ValorSelectRevisao(corte, "Categoria").Should().Be("Lazer", "a sugestão de A não pode chegar ao painel de B");
        ValorSelectRevisao(corte, "Contexto").Should().NotBe("Familiar");
    }

    [Fact]
    public async Task Revisao_SugestaoChegandoDepoisDeFecharPainelEDescartada()
    {
        var gates = new[] { NovoGate(), NovoGate() };
        await using var contexto = CriarContextoRevisaoSequencial((_, chamada) => gates[chamada].Task, duasTransacoes: false);
        var corte = AbrirRevisao(contexto);

        await ClassificarLinha(corte, 0);
        await corte.InvokeAsync(() => corte.Find("button[aria-label='Fechar classificação']").Click());
        gates[0].SetResult(true);
        corte.WaitForAssertion(() => contexto.Services.GetRequiredService<GatedHandler>().Concluidas.Should().Be(1));
        await AguardarRenderAssentar(corte);
        await ClassificarLinha(corte, 0);
        await AguardarRenderAssentar(corte);

        corte.Markup.Should().NotContain(AvisoRegra, "a sugestão da seleção anterior foi descartada");
        ValorSelectRevisao(corte, "Categoria").Should().NotBe("Mercado");
        ValorSelectRevisao(corte, "Contexto").Should().NotBe("Familiar");
        ValorSelectRevisao(corte, "Pessoa").Should().NotBe("Cônjuge");

        gates[1].SetResult(true);
        corte.WaitForAssertion(() => corte.Markup.Should().Contain(AvisoRegra));
    }

    [Fact]
    public async Task Revisao_SugestaoChegandoDepoisDaListaRecarregarEDescartada()
    {
        var gates = new[] { NovoGate(), NovoGate() };
        await using var contexto = CriarContextoRevisaoSequencial((_, chamada) => gates[chamada].Task, duasTransacoes: false);
        var corte = AbrirRevisao(contexto);

        await ClassificarLinha(corte, 0);
        await corte.InvokeAsync(() => corte.FindAll("button").First(b => b.TextContent.Contains("Atualizar")).Click());
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        gates[0].SetResult(true);
        corte.WaitForAssertion(() => contexto.Services.GetRequiredService<GatedHandler>().Concluidas.Should().Be(1));
        await AguardarRenderAssentar(corte);
        await ClassificarLinha(corte, 0);
        await AguardarRenderAssentar(corte);

        corte.Markup.Should().NotContain(AvisoRegra, "a sugestão anterior à recarga foi descartada");
        ValorSelectRevisao(corte, "Categoria").Should().NotBe("Mercado");
        ValorSelectRevisao(corte, "Contexto").Should().NotBe("Familiar");
        ValorSelectRevisao(corte, "Pessoa").Should().NotBe("Cônjuge");
    }

    // ---------- Helpers: edição ----------

    private static IRenderedComponent<EditarTransacao> RenderizarEdicao(BunitContext contexto) =>
        contexto.Render<EditarTransacao>(p => p.Add(x => x.Id, Guid.Parse(TransacaoId)));

    private static void AguardarFormulario(IRenderedComponent<EditarTransacao> corte) =>
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Salvar alterações"));

    private static IElement CampoEdicao(IRenderedComponent<EditarTransacao> corte, string rotulo) =>
        corte.FindAll("label").First(l => l.TextContent.Trim() == rotulo)
            .Closest(".mud-input-control")!.QuerySelector("input,textarea")!;

    private static async Task<IRenderedComponent<MudPopoverProvider>> AbrirSelectEdicao(
        IRenderedComponent<EditarTransacao> corte, BunitContext contexto, string rotulo)
    {
        var provedor = Provedores.GetValue(contexto, _ => throw new InvalidOperationException());
        var label = corte.FindAll("label").First(l => l.TextContent.Trim() == rotulo);
        await corte.InvokeAsync(() => label.Closest(".mud-input-control")!.MouseDown());
        provedor.WaitForAssertion(() => provedor.FindAll(".mud-list-item").Should().NotBeEmpty());
        return provedor;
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

    private static BunitContext CriarContextoEdicao(string contaAtual, bool contaAtualAtiva)
    {
        var contexto = NovoContexto();
        var contas = $$"""
            [{"id":"{{ContaCarteiraId}}","nome":"Carteira","tipo":1,"instituicao":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"},
             {"id":"{{ContaInativaId}}","nome":"Antiga","tipo":2,"instituicao":null,"ativa":{{(contaAtualAtiva ? "true" : "false")}},"criadaEm":"2026-01-01T00:00:00Z"},
             {"id":"{{OutraInativaId}}","nome":"Outra antiga","tipo":2,"instituicao":null,"ativa":false,"criadaEm":"2026-01-01T00:00:00Z"}]
            """;
        var transacao = $$"""
            {"id":"{{TransacaoId}}","data":"2026-11-20","descricao":"MERCADO XYZ 123","descricaoNormalizada":"mercado",
             "valor":45.90,"moeda":"BRL","natureza":2,"contaId":"{{contaAtual}}",
             "contaNome":"x","categoriaId":null,"categoriaNome":null,"contexto":2,"pessoa":2,
             "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
            """;
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && caminho == "/api/contas") return Json(HttpStatusCode.OK, contas);
            if (request.Method == HttpMethod.Get && caminho == $"/api/transacoes/{TransacaoId}") return Json(HttpStatusCode.OK, transacao);
            if (request.Method == HttpMethod.Put) return Json(HttpStatusCode.OK, transacao);
            return Json(HttpStatusCode.OK, "[]");
        }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        FinalizarContexto(contexto);
        return contexto;
    }

    // ---------- Helpers: revisão ----------

    private static IRenderedComponent<RevisaoTransacoes> AbrirRevisao(BunitContext contexto)
    {
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        return corte;
    }

    private static Task Classificar(IRenderedComponent<RevisaoTransacoes> corte) =>
        corte.InvokeAsync(() => corte.FindAll("button")
            .First(b => b.TextContent.Contains("Classificar") && !b.TextContent.Contains("Salvar")).Click());

    private static string? ValorSelectRevisao(IRenderedComponent<RevisaoTransacoes> corte, string rotulo) =>
        corte.FindAll("label").FirstOrDefault(l => l.TextContent.Trim() == rotulo)
            ?.Closest(".mud-input-control")?.QuerySelector("input")?.GetAttribute("value");

    private static async Task EscolherNoSelectRevisao(
        IRenderedComponent<RevisaoTransacoes> corte, BunitContext contexto, string rotulo, string opcao)
    {
        var provedor = Provedores.GetValue(contexto, _ => throw new InvalidOperationException());
        var label = corte.FindAll("label").First(l => l.TextContent.Trim() == rotulo);
        await corte.InvokeAsync(() => label.Closest(".mud-input-control")!.MouseDown());
        provedor.WaitForAssertion(() => provedor.FindAll(".mud-list-item").Should().NotBeEmpty());
        await provedor.InvokeAsync(() => provedor.FindAll(".mud-list-item")
            .First(i => i.TextContent.Trim() == opcao).Click());
    }

    private static bool RequisicaoDeSugestaoConcluida(BunitContext contexto) =>
        contexto.Services.GetRequiredService<GatedHandler>().Concluidas > 0;

    private static TaskCompletionSource<bool> NovoGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Task ClassificarLinha(IRenderedComponent<RevisaoTransacoes> corte, int indice) =>
        corte.InvokeAsync(() => corte.FindAll("button")
            .Where(b => b.TextContent.Contains("Classificar") && !b.TextContent.Contains("Salvar"))
            .ElementAt(indice).Click());

    /// <summary>
    /// Deixa os callbacks pendentes do renderer rodarem (a continuação do handler é postada no
    /// contexto de sincronização do componente) antes de afirmar uma ausência de efeito.
    /// </summary>
    private static async Task AguardarRenderAssentar(IRenderedComponent<RevisaoTransacoes> corte)
    {
        for (var i = 0; i < 5; i++)
        {
            await Task.Yield();
            await corte.InvokeAsync(() => { });
        }
    }

    private static BunitContext CriarContextoRevisao(Task liberarSugestao) =>
        CriarContextoRevisaoSequencial((_, _) => liberarSugestao, duasTransacoes: false);

    /// <summary>
    /// aguardar(idDaTransacao, numeroDaChamadaParaEssaTransacao) devolve a tarefa que segura a resposta.
    /// </summary>
    private static BunitContext CriarContextoRevisaoSequencial(Func<string, int, Task> aguardar, bool duasTransacoes)
    {
        var contexto = NovoContexto();
        var chamadas = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
        var segunda = duasTransacoes
            ? $$"""
              ,{"id":"{{OutraId}}","data":"2026-11-21","descricao":"padaria","descricaoNormalizada":"padaria",
              "valor":7.5,"moeda":"BRL","natureza":1,"contaId":"{{ContaCarteiraId}}","contaNome":"Carteira",
              "categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,"classificada":false,"observacao":null,
              "importadaEm":"2026-11-21T12:00:00Z","classificadaEm":null}
              """
            : string.Empty;
        var lista = $$"""
            [{"id":"{{TransacaoId}}","data":"2026-11-20","descricao":"mercado","descricaoNormalizada":"mercado",
              "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"{{ContaCarteiraId}}","contaNome":"Carteira",
              "categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,"classificada":false,"observacao":null,
              "importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}{{segunda}}]
            """;
        var sugestaoOutra = $$"""
            {"temSugestao":true,"categoriaId":"{{CategoriaLazerId}}","categoriaNome":"Lazer",
             "contexto":null,"pessoa":null,"origem":"Historico","regraId":null}
            """;
        var categorias = $$"""
            [{"id":"{{CategoriaMercadoId}}","nome":"Mercado","categoriaPaiId":null},
             {"id":"{{CategoriaLazerId}}","nome":"Lazer","categoriaPaiId":null}]
            """;
        var sugestao = $$"""
            {"temSugestao":true,"categoriaId":"{{CategoriaMercadoId}}","categoriaNome":"Mercado",
             "contexto":2,"pessoa":2,"origem":"RegraAutomatica","regraId":null}
            """;
        var handler = new GatedHandler(async request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get)
            {
                if (caminho == "/api/categorias") return Json(HttpStatusCode.OK, categorias);
                if (caminho == "/api/tags") return Json(HttpStatusCode.OK, "[]");
                if (caminho == "/api/transacoes/pendentes") return Json(HttpStatusCode.OK, lista);
                if (caminho.EndsWith("/sugestao-classificacao"))
                {
                    var id = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries)[2];
                    var chamada = chamadas.AddOrUpdate(id, 0, (_, n) => n + 1);
                    await aguardar(id, chamada);
                    return Json(HttpStatusCode.OK, id == OutraId ? sugestaoOutra : sugestao);
                }
            }
            return Json(HttpStatusCode.NotFound, "{}");
        });
        contexto.Services.AddSingleton(handler);
        contexto.Services.AddSingleton<IHttpClientFactory>(new GatedFactory(handler));
        FinalizarContexto(contexto);
        return contexto;
    }

    // ---------- Infra comum ----------

    private static BunitContext NovoContexto()
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        return contexto;
    }

    private static void FinalizarContexto(BunitContext contexto)
    {
        Provedores.Add(contexto, contexto.Render<MudPopoverProvider>());
        contexto.Render<MudSnackbarProvider>();
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class GatedHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        private int _concluidas;
        public int Concluidas => _concluidas;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var resposta = await responder(request);
            if (request.RequestUri!.AbsolutePath.EndsWith("/sugestao-classificacao"))
                Interlocked.Increment(ref _concluidas);
            return resposta;
        }
    }

    private sealed class GatedFactory(GatedHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
