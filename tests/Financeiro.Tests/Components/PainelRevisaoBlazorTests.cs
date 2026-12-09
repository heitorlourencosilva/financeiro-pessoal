using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class PainelRevisaoBlazorTests
{
    private const string TransacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
    private const string OutraId = "c78ef6f8-d104-497b-bdc2-68ae71704595";
    private const string PainelSeletor = "aside[aria-label='Classificação da transação']";
    private const string FundoSeletor = ".classification-backdrop";
    private const string LinhaSelecionada = "revisao-linha-selecionada";

    [Fact]
    public async Task Classificar_PainelAbertoExpoeSemanticaDeDialogo()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 0);

        var painel = corte.Find(PainelSeletor);
        painel.GetAttribute("role").Should().Be("dialog");
        painel.GetAttribute("aria-modal").Should().Be("true");
        var idTitulo = painel.GetAttribute("aria-labelledby");
        idTitulo.Should().NotBeNullOrWhiteSpace();
        var titulo = painel.QuerySelector($"[id='{idTitulo}']");
        titulo.Should().NotBeNull("aria-labelledby deve apontar para um elemento dentro do painel");
        titulo!.TextContent.Should().Contain("mercado");
    }

    [Fact]
    public async Task Classificar_PainelAbertoRenderizaFundoEscurecido()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 0);

        corte.FindAll(FundoSeletor).Should().HaveCount(1);
    }

    [Fact]
    public async Task ClicarNoFundo_FechaOPainel()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);

        await corte.InvokeAsync(() => corte.Find(FundoSeletor).Click());

        corte.WaitForAssertion(() => corte.FindAll(PainelSeletor).Should().BeEmpty());
    }

    [Fact]
    public async Task PressionarEscape_FechaOPainel()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);

        await corte.InvokeAsync(() => corte.Find(PainelSeletor).KeyDown(new KeyboardEventArgs { Key = "Escape" }));

        corte.WaitForAssertion(() => corte.FindAll(PainelSeletor).Should().BeEmpty());
    }

    [Fact]
    public async Task PressionarOutraTecla_NaoFechaOPainel()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);

        await corte.InvokeAsync(() => corte.Find(PainelSeletor).KeyDown(new KeyboardEventArgs { Key = "Enter" }));

        corte.FindAll(PainelSeletor).Should().HaveCount(1);
    }

    [Fact]
    public async Task Classificar_MarcaApenasALinhaSelecionada()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 1);

        var marcadas = corte.FindAll($"tr.{LinhaSelecionada}");
        marcadas.Should().HaveCount(1);
        marcadas[0].TextContent.Should().Contain("padaria").And.NotContain("mercado");
    }

    [Fact]
    public async Task FecharPainel_RemoveMarcacaoDeTodasAsLinhas()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);
        corte.FindAll($"tr.{LinhaSelecionada}").Should().HaveCount(1);

        await corte.InvokeAsync(() => corte.Find("button[aria-label='Fechar classificação']").Click());

        corte.WaitForAssertion(() => corte.FindAll(PainelSeletor).Should().BeEmpty());
        corte.FindAll($"tr.{LinhaSelecionada}").Should().BeEmpty();
    }

    [Fact]
    public async Task Classificar_MoveOFocoParaDentroDoPainel()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 0);

        corte.WaitForAssertion(() => contexto.JSInterop.VerifyFocusAsyncInvoke());
    }

    [Fact]
    public async Task PressionarEscape_ComListaDeSelectAberta_NaoFechaOPainel()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);
        var select = corte.FindComponents<MudBlazor.MudSelect<string>>().First(s => s.Instance.Label == "Contexto");
        await corte.InvokeAsync(() => select.Instance.OpenMenu());
        corte.WaitForAssertion(() => select.Find("[role=combobox]").GetAttribute("aria-expanded").Should().Be("true"));

        await corte.InvokeAsync(() => corte.Find(PainelSeletor).KeyDown(new KeyboardEventArgs { Key = "Escape" }));

        corte.FindAll(PainelSeletor).Should().HaveCount(1, "Escape com lista aberta deve fechar só a lista");
    }

    [Fact]
    public async Task PressionarEscape_DevolveOFocoAoBotaoClassificarDaLinha()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);
        corte.WaitForAssertion(() => contexto.JSInterop.VerifyFocusAsyncInvoke());
        var botao = corte.FindAll("button")
            .Where(b => b.TextContent.Contains("Classificar") && !b.TextContent.Contains("Salvar"))
            .ElementAt(0);

        await corte.InvokeAsync(() => corte.Find(PainelSeletor).KeyDown(new KeyboardEventArgs { Key = "Escape" }));

        corte.WaitForAssertion(() => corte.FindAll(PainelSeletor).Should().BeEmpty());
        corte.WaitForAssertion(() =>
        {
            var invocacoes = contexto.JSInterop.Invocations
                .Where(i => i.Identifier == "Blazor._internal.domWrapper.focus").ToList();
            invocacoes.Should().HaveCount(2, "uma ao abrir (painel) e outra ao fechar (botão Classificar)");
            var idPainel = ((Microsoft.AspNetCore.Components.ElementReference)invocacoes[0].Arguments[0]!).Id;
            var idFechar = ((Microsoft.AspNetCore.Components.ElementReference)invocacoes[1].Arguments[0]!).Id;
            idFechar.Should().NotBeNullOrWhiteSpace();
            idFechar.Should().NotBe(idPainel, "ao fechar o foco não vai para o painel, e sim para o botão Classificar");
        });
    }

    [Fact]
    public async Task Classificar_ConteudoDoPainelFicaDentroDeMudFocusTrap()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 0);

        var armadilha = corte.FindComponent<MudBlazor.MudFocusTrap>();
        armadilha.Markup.Should().Contain("Salvar classificação").And.Contain("Fechar classificação");
        corte.Find(PainelSeletor).QuerySelector(".mud-focus-trap").Should().NotBeNull();
    }

    [Fact]
    public async Task Classificar_CampoNovaTagNaoEObrigatorio()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 0);

        var campo = corte.FindComponents<MudBlazor.MudTextField<string>>().First(c => c.Instance.Label == "Nova tag");
        campo.Instance.Required.Should().BeFalse("tags são opcionais");
    }

    [Fact]
    public async Task Classificar_FocusTrapNaoMoveOFocoInicialParaOPrimeiroBotao()
    {
        await using var contexto = CriarContexto();
        var corte = AbrirRevisao(contexto);

        await Classificar(corte, 0);

        corte.FindComponent<MudBlazor.MudFocusTrap>().Instance.DefaultFocus
            .Should().Be(MudBlazor.DefaultFocus.None);
    }

    [Fact]
    public async Task SalvarClassificacao_LinhaSomeEFocoVaiParaOTituloDaPagina()
    {
        await using var contexto = CriarContexto(classificacaoComSucesso: true);
        var corte = AbrirRevisao(contexto);
        await Classificar(corte, 0);
        corte.WaitForAssertion(() => contexto.JSInterop.VerifyFocusAsyncInvoke());
        var idPainel = ((Microsoft.AspNetCore.Components.ElementReference)contexto.JSInterop.Invocations
            .First(i => i.Identifier == "Blazor._internal.domWrapper.focus").Arguments[0]!).Id;
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Categoria"));

        await corte.InvokeAsync(() => corte.FindAll("button")
            .First(b => b.TextContent.Contains("Salvar classificação")).Click());

        corte.WaitForAssertion(() => corte.FindAll(PainelSeletor).Should().BeEmpty());
        corte.Markup.Should().NotContain("mercado", "a transação classificada sai da fila");
        corte.WaitForAssertion(() =>
        {
            corte.FindAll("[tabindex='-1']").Where(e => e.TextContent.Trim() == "Revisão")
                .Should().HaveCount(1, "o título da página precisa ser focável (tabindex=-1) como fallback");
            var invocacoes = contexto.JSInterop.Invocations
                .Where(i => i.Identifier == "Blazor._internal.domWrapper.focus").ToList();
            invocacoes.Should().HaveCountGreaterThan(1);
            ((Microsoft.AspNetCore.Components.ElementReference)invocacoes[^1].Arguments[0]!).Id
                .Should().NotBe(idPainel);
        });
    }

    [Fact]
    public async Task SemSelecao_NaoRenderizaPainelNemFundo()
    {
        await using var contexto = CriarContexto();

        var corte = AbrirRevisao(contexto);

        corte.FindAll(PainelSeletor).Should().BeEmpty();
        corte.FindAll(FundoSeletor).Should().BeEmpty();
    }

    private static IRenderedComponent<RevisaoTransacoes> AbrirRevisao(BunitContext contexto)
    {
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        return corte;
    }

    private static Task Classificar(IRenderedComponent<RevisaoTransacoes> corte, int indice) =>
        corte.InvokeAsync(() => corte.FindAll("button")
            .Where(b => b.TextContent.Contains("Classificar") && !b.TextContent.Contains("Salvar"))
            .ElementAt(indice).Click());

    private static string ListaJson(bool apenasOutra = false)
    {
        static string Item(string id, string desc) => $$"""
            {"id":"{{id}}","data":"2026-11-20","descricao":"{{desc}}","descricaoNormalizada":"{{desc}}",
             "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
             "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,
             "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
            """;
        return apenasOutra ? "[" + Item(OutraId, "padaria") + "]" : "[" + Item(TransacaoId, "mercado") + "," + Item(OutraId, "padaria") + "]";
    }

    private const string SemSugestao =
        """{"temSugestao":false,"categoriaId":null,"categoriaNome":null,"contexto":null,"pessoa":null,"origem":null,"regraId":null}""";

    private const string CategoriaId = "d88ef6f8-d104-497b-bdc2-68ae71704596";

    private static BunitContext CriarContexto(bool classificacaoComSucesso = false)
    {
        var classificada = false;
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get)
            {
                if (caminho == "/api/categorias")
                    return Resposta(HttpStatusCode.OK, classificacaoComSucesso
                        ? $$"""[{"id":"{{CategoriaId}}","nome":"Mercado","categoriaPaiId":null}]"""
                        : "[]");
                if (caminho == "/api/tags") return Resposta(HttpStatusCode.OK, "[]");
                if (caminho == "/api/transacoes/pendentes") return Resposta(HttpStatusCode.OK, classificada ? ListaJson(apenasOutra: true) : ListaJson());
                if (caminho.EndsWith("/sugestao-classificacao"))
                    return Resposta(HttpStatusCode.OK, classificacaoComSucesso
                        ? $$"""{"temSugestao":true,"categoriaId":"{{CategoriaId}}","categoriaNome":"Mercado","contexto":null,"pessoa":null,"origem":null,"regraId":null}"""
                        : SemSugestao);
            }
            if (request.Method == HttpMethod.Put && caminho.EndsWith("/classificar") && classificacaoComSucesso)
            {
                classificada = true;
                return Resposta(HttpStatusCode.OK, "{}");
            }
            return Resposta(HttpStatusCode.NotFound, "{}");
        }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        contexto.Render<MudBlazor.MudPopoverProvider>();
        contexto.Render<MudBlazor.MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
