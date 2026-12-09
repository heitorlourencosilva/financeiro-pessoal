using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Layout;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class MenuTransacoesEdicaoBlazorTests
{
    [Fact]
    public async Task Menu_TransacoesFicaAtivoNaEdicao()
    {
        await using var contexto = CriarContexto();
        contexto.Services.GetRequiredService<NavigationManager>()
            .NavigateTo($"/transacoes/{Guid.NewGuid()}/editar");

        var corte = RenderizarLayout(contexto);

        var ativos = corte.FindAll(".mud-nav-link.active");
        ativos.Should().HaveCount(1);
        ativos[0].TextContent.Trim().Should().Be("Transações");
    }

    [Theory]
    [InlineData("/transacoes/nova", "Nova transação")]
    [InlineData("/transacoes/revisao", "Revisão")]
    [InlineData("/transacoes/importar", "Importar CSV")]
    public async Task Menu_TransacoesNaoFicaAtivoEmRotasIrmas(string rota, string textoEsperado)
    {
        await using var contexto = CriarContexto();
        contexto.Services.GetRequiredService<NavigationManager>().NavigateTo(rota);

        var corte = RenderizarLayout(contexto);

        var ativos = corte.FindAll(".mud-nav-link.active");
        ativos.Should().HaveCount(1);
        ativos[0].TextContent.Trim().Should().Be(textoEsperado);
    }

    private static IRenderedComponent<MainLayout> RenderizarLayout(BunitContext contexto) =>
        contexto.Render<MainLayout>(p => p.Add(l => l.Body, (RenderFragment)(_ => { })));

    private static BunitContext CriarContexto()
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        return contexto;
    }
}
