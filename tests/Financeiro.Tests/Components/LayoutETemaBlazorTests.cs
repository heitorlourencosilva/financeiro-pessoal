using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Layout;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using MudBlazor.Utilities;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class LayoutETemaBlazorTests
{
    [Fact]
    public async Task Tema_PrimariaEVerdeESecundariaNeutra()
    {
        await using var contexto = CriarContexto();

        var paleta = ObterPaletaClara(contexto);

        Hex(paleta.Primary).Should().BeEquivalentTo("#1f5b43");
        Hex(paleta.Secondary).Should().BeEquivalentTo("#657068");
    }

    [Fact]
    public async Task Tema_TextoESuperficiesUsamPaletaDoApp()
    {
        await using var contexto = CriarContexto();

        var paleta = ObterPaletaClara(contexto);

        Hex(paleta.TextPrimary).Should().BeEquivalentTo("#17211b");
        Hex(paleta.Background).Should().BeEquivalentTo("#f2f4ef");
        Hex(paleta.Surface).Should().BeEquivalentTo("#fbfcfa");
        Hex(paleta.DrawerBackground).Should().BeEquivalentTo("#17211b");
    }

    [Theory]
    [InlineData("/transacoes/nova", "Nova transação")]
    [InlineData("/transacoes/revisao", "Revisão")]
    [InlineData("/transacoes", "Transações")]
    public async Task Menu_ApenasOLinkDaRotaAtualFicaAtivo(string rota, string textoEsperado)
    {
        await using var contexto = CriarContexto();
        contexto.Services.GetRequiredService<NavigationManager>().NavigateTo(rota);

        var corte = RenderizarLayout(contexto);

        var ativos = corte.FindAll(".mud-nav-link.active");
        ativos.Should().HaveCount(1, "somente o link da própria rota deve estar ativo");
        ativos[0].TextContent.Trim().Should().Be(textoEsperado);
    }

    [Theory]
    [InlineData(typeof(Transacoes), "Transações")]
    [InlineData(typeof(NovaTransacao), "Nova transação")]
    [InlineData(typeof(RevisaoTransacoes), "Revisão")]
    [InlineData(typeof(EditarTransacao), "Editar transação")]
    [InlineData(typeof(RelatoriosPorConta), "Por conta")]
    [InlineData(typeof(RelatoriosComposicao), "Composição")]
    [InlineData(typeof(RelatoriosFluxoCaixa), "Fluxo realizado")]
    [InlineData(typeof(RelatoriosComparacao), "Comparação")]
    [InlineData(typeof(Contas), "Contas")]
    [InlineData(typeof(Categorias), "Categorias")]
    [InlineData(typeof(RegrasClassificacao), "Regras de classificação")]
    [InlineData(typeof(ImportarTransacoes), "Importar CSV Itaú")]
    public async Task Pagina_PossuiExatamenteUmH1ComOTitulo(Type pagina, string titulo)
    {
        await using var contexto = CriarContexto();

        var corte = contexto.Render(builder =>
        {
            builder.OpenComponent(0, pagina);
            if (pagina == typeof(EditarTransacao))
                builder.AddAttribute(1, nameof(EditarTransacao.Id), Guid.NewGuid());
            builder.CloseComponent();
        });

        corte.WaitForAssertion(() =>
        {
            var h1 = corte.FindAll("h1");
            h1.Should().HaveCount(1);
            h1[0].TextContent.Trim().Should().Be(titulo);
        });
    }

    private static string Hex(MudColor cor) => cor.ToString(MudColorOutputFormats.Hex);

    private static Palette ObterPaletaClara(BunitContext contexto)
    {
        var corte = RenderizarLayout(contexto);
        var tema = corte.FindComponent<MudThemeProvider>().Instance.Theme;
        tema.Should().NotBeNull("o layout deve definir o tema do app");
        return tema!.PaletteLight;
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
