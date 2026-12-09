using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class ValidacaoPeriodoBlazorTests
{
    private const string MensagemIntervalo = "A data inicial deve ser igual ou anterior à data final.";

    [Fact]
    public async Task RelatoriosComposicao_ConsultarComIntervaloInvertido_MostraErroESemRequisicao()
        => await VerificarIntervaloInvertido<RelatoriosComposicao>("/api/relatorios/composicao");

    [Fact]
    public async Task RelatoriosPorConta_ConsultarComIntervaloInvertido_MostraErroESemRequisicao()
        => await VerificarIntervaloInvertido<RelatoriosPorConta>("/api/relatorios/por-conta");

    [Fact]
    public async Task RelatoriosFluxoCaixa_ConsultarComIntervaloInvertido_MostraErroESemRequisicao()
        => await VerificarIntervaloInvertido<RelatoriosFluxoCaixa>("/api/relatorios/fluxo-caixa");

    [Fact]
    public async Task Transacoes_ConsultarComIntervaloInvertido_MostraErroESemRequisicao()
        => await VerificarIntervaloInvertido<Transacoes>("/api/transacoes");

    [Fact]
    public async Task RelatoriosComparacao_PeriodoAInvertido_MostraErroESemRequisicao()
    {
        // Arrange
        await using var contexto = CriarContexto(out var handler);
        var corte = contexto.Render<RelatoriosComparacao>();
        corte.WaitForAssertion(() => Chamadas(handler, "/api/relatorios/comparacao").Should().Be(1));
        var inputs = corte.FindAll("input[type='date']");
        inputs[0].Change("2026-11-20");
        inputs[1].Change("2026-11-10");

        // Act
        corte.FindAll("button").First(b => b.TextContent.Contains("Comparar")).Click();

        // Assert
        corte.WaitForAssertion(() =>
            corte.Find("[role='alert']").TextContent.Trim()
                .Should().Be("No período A, a data inicial deve ser igual ou anterior à data final."));
        Chamadas(handler, "/api/relatorios/comparacao").Should().Be(1);
    }

    [Fact]
    public async Task RelatoriosComparacao_PeriodoBInvertido_MostraErroESemRequisicao()
    {
        // Arrange
        await using var contexto = CriarContexto(out var handler);
        var corte = contexto.Render<RelatoriosComparacao>();
        corte.WaitForAssertion(() => Chamadas(handler, "/api/relatorios/comparacao").Should().Be(1));
        var inputs = corte.FindAll("input[type='date']");
        inputs[2].Change("2026-11-20");
        inputs[3].Change("2026-11-10");

        // Act
        corte.FindAll("button").First(b => b.TextContent.Contains("Comparar")).Click();

        // Assert
        corte.WaitForAssertion(() =>
            corte.Find("[role='alert']").TextContent.Trim()
                .Should().Be("No período B, a data inicial deve ser igual ou anterior à data final."));
        Chamadas(handler, "/api/relatorios/comparacao").Should().Be(1);
    }

    private static async Task VerificarIntervaloInvertido<TComponente>(string caminho)
        where TComponente : IComponent
    {
        // Arrange
        await using var contexto = CriarContexto(out var handler);
        var corte = contexto.Render<TComponente>();
        corte.WaitForAssertion(() => Chamadas(handler, caminho).Should().Be(1));
        var inputs = corte.FindAll("input[type='date']");
        inputs[0].Change("2026-11-20");
        inputs[1].Change("2026-11-10");

        // Act
        corte.FindAll("button").First(b => b.TextContent.Contains("Consultar")).Click();

        // Assert
        corte.WaitForAssertion(() =>
            corte.Find("[role='alert']").TextContent.Trim().Should().Be(MensagemIntervalo));
        Chamadas(handler, caminho).Should().Be(1);
    }

    private static int Chamadas(RecordingHttpMessageHandler handler, string caminho) =>
        handler.Requests.Count(r => r.Path == caminho);

    private static BunitContext CriarContexto(out RecordingHttpMessageHandler handler)
    {
        handler = new RecordingHttpMessageHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/relatorios/composicao" => Json("""{"receitas":[],"despesas":[]}"""),
            "/api/relatorios/por-conta" => Json("""{"linhas":[],"total":{"contaId":"00000000-0000-0000-0000-000000000000","contaNome":"TOTAL","totalReceitas":0,"totalDespesas":0,"totalTransferencias":0,"totalInvestimentos":0,"saldoPeriodo":0}}"""),
            "/api/relatorios/fluxo-caixa" => Json("""{"dataInicio":"2026-11-01","dataFim":"2026-11-17","saldoInicial":0,"totalEntradas":0,"totalSaidas":0,"saldoFinal":0,"diario":[]}"""),
            "/api/relatorios/comparacao" => Json("""{"periodoA":{"inicio":"2026-10-01","fim":"2026-10-31","totalReceitas":0,"totalDespesas":0,"saldo":0},"periodoB":{"inicio":"2026-11-01","fim":"2026-11-17","totalReceitas":0,"totalDespesas":0,"saldo":0},"receitas":[],"despesas":[]}"""),
            _ => Json("[]")
        });
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(handler);
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        contexto.Render<MudBlazor.MudPopoverProvider>();
        contexto.Render<MudBlazor.MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
