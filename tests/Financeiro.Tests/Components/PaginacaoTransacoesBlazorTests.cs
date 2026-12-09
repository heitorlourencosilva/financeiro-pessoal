using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class PaginacaoTransacoesBlazorTests
{
    [Fact]
    public async Task Transacoes_Com120Registros_MostraApenas50LinhasEPaginacaoEmPortugues()
    {
        await using var contexto = CriarContexto(ListaJson(120));

        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() =>
        {
            corte.FindAll("tbody tr").Should().HaveCount(50);
            corte.Markup.Should().Contain("120 registro(s)");
            corte.Markup.Should().Contain("1-50 de 120");
        });
    }

    [Fact]
    public async Task Transacoes_Com120Registros_NaoOferecerSeletorDeLinhasPorPagina()
    {
        await using var contexto = CriarContexto(ListaJson(120));

        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("1-50 de 120"));
        corte.FindAll(".mud-table-pagination-select").Should().BeEmpty();
        corte.Markup.Should().NotContain("Rows per page");
    }

    [Fact]
    public async Task Transacoes_Com10Registros_MostraTodasAsLinhas()
    {
        await using var contexto = CriarContexto(ListaJson(10));

        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() =>
        {
            corte.FindAll("tbody tr").Should().HaveCount(10);
            corte.Markup.Should().Contain("10 registro(s)");
        });
    }

    [Fact]
    public async Task Transacoes_Com120Registros_BotoesDoPaginadorTemAriaLabelEmPortugues()
    {
        await using var contexto = CriarContexto(ListaJson(120));

        var corte = contexto.Render<Transacoes>();

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("1-50 de 120"));
        var rotulos = corte.FindAll(".mud-table-pagination button[aria-label]")
            .Select(b => b.GetAttribute("aria-label")).ToArray();
        rotulos.Should().BeEquivalentTo(
            new[] { "Primeira página", "Página anterior", "Próxima página", "Última página" });
        corte.Markup.Should().NotContain("First page").And.NotContain("Previous page")
            .And.NotContain("Next page").And.NotContain("Last page");
    }

    [Theory]
    [InlineData("MudTablePager_FirstPage", "Primeira página")]
    [InlineData("MudTablePager_PreviousPage", "Página anterior")]
    [InlineData("MudTablePager_NextPage", "Próxima página")]
    [InlineData("MudTablePager_LastPage", "Última página")]
    public void LocalizerPtBr_ChavesDoPaginadorRetornamPortugues(string chave, string esperado)
    {
        using var provedor = CriarProvedorPtBr();

        var traducao = provedor.GetRequiredService<MudLocalizer>()[chave];

        traducao.ResourceNotFound.Should().BeFalse();
        traducao.Value.Should().Be(esperado);
    }

    [Fact]
    public void LocalizerPtBr_ChaveDesconhecidaCaiNoComportamentoPadraoDoMudBlazor()
    {
        using var provedor = CriarProvedorPtBr();

        var traducao = provedor.GetRequiredService<MudLocalizer>()["Chave_Inexistente_Xyz"];

        traducao.ResourceNotFound.Should().BeTrue();
    }

    private static ServiceProvider CriarProvedorPtBr()
    {
        var servicos = new ServiceCollection();
        servicos.AddLogging();
        servicos.AddMudServicesPtBr();
        return servicos.BuildServiceProvider();
    }

    private static string ListaJson(int quantidade)
    {
        var itens = Enumerable.Range(1, quantidade).Select(i => $$"""
            {"id":"{{Guid.NewGuid()}}","data":"2026-11-20","descricao":"item {{i}}","descricaoNormalizada":"ITEM {{i}}",
             "valor":12.5,"moeda":"BRL","natureza":1,"contaId":"123a655b-0741-44b2-96a1-08214711bf8a",
             "contaNome":"Carteira","categoriaId":null,"categoriaNome":null,"contexto":0,"pessoa":0,
             "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
            """);
        return "[" + string.Join(",", itens) + "]";
    }

    private static BunitContext CriarContexto(string listaJson)
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServicesPtBr();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            var json = request.Method == HttpMethod.Get && (caminho == "/api/categorias" || caminho == "/api/tags" || caminho == "/api/contas")
                ? "[]"
                : listaJson;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        contexto.Render<MudPopoverProvider>();
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }
}
