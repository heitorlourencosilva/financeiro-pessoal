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

public sealed class ExcluirTransacaoBlazorTests
{
    private const string TransacaoId = "b68ef6f8-d104-497b-bdc2-68ae71704594";
    private const string OutraId = "c78ef6f8-d104-497b-bdc2-68ae71704595";
    private const string Aria = "button[aria-label='Excluir transação']";

    [Fact]
    public async Task Transacoes_BotaoExcluirExisteEmCadaLinha()
    {
        await using var contexto = CriarContexto(_ => Ok());
        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() => corte.FindAll(Aria).Should().HaveCount(2));
    }

    [Fact]
    public async Task Transacoes_ConfirmarExclusaoEnviaDeleteERemoveLinhaComSnackbar()
    {
        var excluida = false;
        await using var contexto = CriarContexto(request =>
        {
            if (request.Method == HttpMethod.Delete) { excluida = true; return new HttpResponseMessage(HttpStatusCode.NoContent); }
            return Ok(excluida ? ListaJson(OutraId, "padaria") : ListaJson(TransacaoId, "mercado", OutraId, "padaria"));
        });
        var corte = contexto.Render<Transacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Excluir").Click());

        var handler = contexto.Services.GetRequiredService<RecordingHttpMessageHandler>();
        handler.Requests.Should().Contain(r => r.Method == HttpMethod.Delete && r.Path == $"/api/transacoes/{TransacaoId}");
        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().NotContain("mercado");
            corte.Markup.Should().Contain("padaria");
        });
        contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
            .Should().Contain(s => s.Message != null && s.Message.Contains("Transação excluída."));
    }

    [Fact]
    public async Task Transacoes_CancelarNaoEnviaDelete()
    {
        await using var contexto = CriarContexto(_ => Ok());
        var corte = contexto.Render<Transacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Cancelar").Click());

        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Delete);
        corte.Markup.Should().Contain("mercado");
    }

    [Fact]
    public async Task Transacoes_ErroHttpNoDeleteMostraErroEMantemLinha()
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Delete
            ? Resposta(HttpStatusCode.InternalServerError, """{"detail":"falhou"}""")
            : Ok());
        var corte = contexto.Render<Transacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Excluir").Click());

        corte.WaitForAssertion(() =>
        {
            contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
                .Requests.Should().Contain(r => r.Method == HttpMethod.Delete);
            corte.Markup.Should().Contain("mercado");
            (corte.Markup + contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
                .Aggregate("", (a, s) => a + s.Message)).Should().ContainAny("Não foi possível excluir", "falhou");
        });
        contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
            .Should().NotContain(s => s.Message != null && s.Message.Contains("Transação excluída."));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task Transacoes_ErroDaApiNoDeleteExibeMensagemDaApiNoSnackbar(HttpStatusCode status)
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Delete
            ? Resposta(status, """{"errors":[{"name":"id","reason":"A transação já foi conciliada."}]}""")
            : Ok());
        var corte = contexto.Render<Transacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Excluir").Click());

        corte.WaitForAssertion(() =>
            contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
                .Should().Contain(s => s.Message != null && s.Message.Contains("A transação já foi conciliada.")));
        corte.Markup.Should().Contain("mercado");
    }

    [Fact]
    public async Task Revisao_BotaoExcluirExisteEmCadaItemPendente()
    {
        await using var contexto = CriarContexto(_ => Ok());
        var corte = contexto.Render<RevisaoTransacoes>();

        corte.WaitForAssertion(() => corte.FindAll(Aria).Should().HaveCount(2));
    }

    [Fact]
    public async Task Revisao_ConfirmarExclusaoEnviaDeleteERemoveItem()
    {
        var excluida = false;
        await using var contexto = CriarContexto(request =>
        {
            if (request.Method == HttpMethod.Delete) { excluida = true; return new HttpResponseMessage(HttpStatusCode.NoContent); }
            return Ok(excluida ? ListaJson(OutraId, "padaria") : ListaJson(TransacaoId, "mercado", OutraId, "padaria"));
        });
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Excluir").Click());

        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().Contain(r => r.Method == HttpMethod.Delete && r.Path == $"/api/transacoes/{TransacaoId}");
        corte.WaitForAssertion(() =>
        {
            corte.Markup.Should().NotContain("mercado");
            corte.Markup.Should().Contain("padaria");
        });
        contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
            .Should().Contain(s => s.Message != null && s.Message.Contains("Transação excluída."));
    }

    [Fact]
    public async Task Revisao_ExcluirTransacaoSelecionadaFechaPainelDeClassificacao()
    {
        var excluida = false;
        await using var contexto = CriarContexto(request =>
        {
            if (request.Method == HttpMethod.Delete) { excluida = true; return new HttpResponseMessage(HttpStatusCode.NoContent); }
            return Ok(excluida ? ListaJson(OutraId, "padaria") : ListaJson(TransacaoId, "mercado", OutraId, "padaria"));
        });
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();
        await corte.InvokeAsync(() =>
            corte.FindAll("button").First(b => b.TextContent.Contains("Classificar")).Click());
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Salvar classificação"));

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Excluir").Click());

        corte.WaitForAssertion(() => corte.Markup.Should().NotContain("Salvar classificação"));
    }

    [Fact]
    public async Task Revisao_CancelarNaoEnviaDelete()
    {
        await using var contexto = CriarContexto(_ => Ok());
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Cancelar").Click());

        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Delete);
    }

    [Fact]
    public async Task Revisao_ErroHttpNoDeleteMantemItem()
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Delete
            ? Resposta(HttpStatusCode.InternalServerError, """{"detail":"falhou"}""")
            : Ok());
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("mercado"));
        var dialogos = contexto.Render<MudDialogProvider>();

        await corte.InvokeAsync(() => corte.FindAll(Aria)[0].Click());
        dialogos.WaitForAssertion(() => dialogos.Markup.Should().Contain("Excluir transação?"));
        await dialogos.InvokeAsync(() => BotaoDialogo(dialogos, "Excluir").Click());

        corte.WaitForAssertion(() =>
        {
            contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
                .Requests.Should().Contain(r => r.Method == HttpMethod.Delete);
            corte.Markup.Should().Contain("mercado");
        });
        contexto.Services.GetRequiredService<ISnackbar>().ShownSnackbars
            .Should().NotContain(s => s.Message != null && s.Message.Contains("Transação excluída."));
    }

    private static AngleSharp.Dom.IElement BotaoDialogo(IRenderedComponent<MudDialogProvider> dialogos, string texto) =>
        dialogos.FindAll("button").Single(b => b.TextContent.Trim() == texto);

    private static string ListaJson(params string[] idsEDescricoes)
    {
        var itens = new List<string>();
        for (var i = 0; i < idsEDescricoes.Length; i += 2)
            itens.Add($$"""
                {"id":"{{idsEDescricoes[i]}}","data":"2026-11-20","descricao":"{{idsEDescricoes[i + 1]}}","descricaoNormalizada":"{{idsEDescricoes[i + 1]}}",
                 "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
                 "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":0,"pessoa":0,
                 "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
                """);
        return "[" + string.Join(",", itens) + "]";
    }

    private static HttpResponseMessage Ok(string? lista = null) =>
        Resposta(HttpStatusCode.OK, lista ?? ListaJson(TransacaoId, "mercado", OutraId, "padaria"));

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
        contexto.Render<MudPopoverProvider>();
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
