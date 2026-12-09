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

// Rótulos em português nas telas e cor neutra para transferência/investimento (D-001/D-003).
public sealed class RotulosNasTelasBlazorTests
{
    private const string ContaId = "123a655b-0741-44b2-96a1-08214711bf8a";

    [Fact]
    public async Task Listagem_ColunaNaturezaMostraRotuloComAcento()
    {
        await using var contexto = CriarContexto();
        var corte = contexto.Render<Transacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("transf"));

        corte.FindAll("td[data-label='Natureza']").Select(td => td.TextContent.Trim())
            .Should().Equal("Transferência", "Investimento", "Receita", "Despesa");
    }

    [Fact]
    public async Task Listagem_ValorDeTransferenciaEInvestimentoEhNeutro_ReceitaEDespesaMantemCores()
    {
        await using var contexto = CriarContexto();
        var corte = contexto.Render<Transacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("transf"));

        var classes = corte.FindAll("td[data-label='Valor'] span").Select(s => s.ClassName ?? "").ToList();
        classes.Should().HaveCount(4);
        foreach (var neutra in classes.Take(2))
        {
            neutra.Should().Contain("valor-neutro");
            neutra.Should().NotContain("positive").And.NotContain("negative");
        }
        classes[2].Should().Contain("positive");
        classes[3].Should().Contain("negative");
    }

    [Fact]
    public async Task Contas_ColunaTipoMostraRotulo()
    {
        await using var contexto = CriarContexto();
        var corte = contexto.Render<Contas>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Nubank"));

        corte.Find("td[data-label='Tipo']").TextContent.Trim().Should().Be("Conta corrente");
    }

    [Fact]
    public async Task Contas_SelectDeTipoListaRotulos()
    {
        await using var contexto = CriarContexto();
        var corte = contexto.Render<Contas>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("Nubank"));

        var itens = await AbrirSelect(corte, contexto, "Tipo de conta");

        itens.Should().Contain(["Conta corrente", "Poupança", "Cartão de crédito", "Carteira digital"]);
        itens.Should().NotContain("ContaCorrente");
    }

    [Fact]
    public async Task NovaTransacao_SelectsMostramRotulos()
    {
        await using var contexto = CriarContexto();
        var corte = contexto.Render<NovaTransacao>();
        corte.WaitForAssertion(() => corte.FindAll("label").Should().Contain(l => l.TextContent.Trim() == "Pessoa"));

        (await AbrirSelect(corte, contexto, "Pessoa")).Should().Contain("Cônjuge").And.NotContain("Conjuge");
        (await AbrirSelect(corte, contexto, "Natureza")).Should().Contain("Transferência").And.NotContain("Transferencia");
    }

    [Fact]
    public async Task Revisao_SelectsDeContextoEPessoaMostramRotulos()
    {
        await using var contexto = CriarContexto();
        var corte = contexto.Render<RevisaoTransacoes>();
        corte.WaitForAssertion(() => corte.Markup.Should().Contain("transf"));
        await corte.InvokeAsync(() => corte.FindAll("button")
            .First(b => b.TextContent.Contains("Classificar") && !b.TextContent.Contains("Salvar")).Click());

        (await AbrirSelect(corte, contexto, "Pessoa")).Should().Contain("Cônjuge").And.NotContain("Conjuge");
    }

    private static async Task<List<string>> AbrirSelect<T>(IRenderedComponent<T> corte, BunitContext contexto, string rotulo)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        var provedor = Provedores.GetValue(contexto, _ => throw new InvalidOperationException());
        var label = corte.FindAll("label").First(l => l.TextContent.Trim() == rotulo);
        await corte.InvokeAsync(() => label.Closest(".mud-input-control")!.MouseDown());
        provedor.WaitForAssertion(() => provedor.FindAll(".mud-list-item").Should().NotBeEmpty());
        var itens = provedor.FindAll(".mud-list-item").Select(i => i.TextContent.Trim()).ToList();
        await corte.InvokeAsync(() => label.Closest(".mud-input-control")!.MouseDown()); // fecha
        return itens;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BunitContext, IRenderedComponent<MudPopoverProvider>> Provedores = new();

    private static string Transacao(string id, string desc, int natureza) => $$"""
        {"id":"{{id}}","data":"2026-11-20","descricao":"{{desc}}","descricaoNormalizada":"{{desc}}",
         "valor":12.5,"moeda":"BRL","natureza":{{natureza}},"contaId":"{{ContaId}}",
         "contaNome":"Nubank","categoriaId":null,"categoriaNome":null,"contexto":1,"pessoa":1,
         "classificada":false,"observacao":null,"importadaEm":"2026-11-20T12:00:00Z","classificadaEm":null}
        """;

    private static string ListaJson() => "[" + string.Join(",",
        Transacao("b68ef6f8-d104-497b-bdc2-68ae71704594", "transf", 3),
        Transacao("b68ef6f8-d104-497b-bdc2-68ae71704595", "aplicacao", 4),
        Transacao("b68ef6f8-d104-497b-bdc2-68ae71704596", "salario", 1),
        Transacao("b68ef6f8-d104-497b-bdc2-68ae71704597", "mercado", 2)) + "]";

    private const string ContasJson =
        $$"""[{"id":"{{ContaId}}","nome":"Nubank","tipo":1,"instituicao":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"}]""";

    private const string SemSugestao =
        """{"temSugestao":false,"categoriaId":null,"categoriaNome":null,"contexto":null,"pessoa":null,"origem":null,"regraId":null}""";

    private static BunitContext CriarContexto()
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(request =>
        {
            var caminho = request.RequestUri!.AbsolutePath;
            if (request.Method != HttpMethod.Get) return Resposta(HttpStatusCode.NotFound, "{}");
            return caminho switch
            {
                "/api/categorias" or "/api/tags" => Resposta(HttpStatusCode.OK, "[]"),
                "/api/contas" => Resposta(HttpStatusCode.OK, ContasJson),
                "/api/transacoes" or "/api/transacoes/pendentes" => Resposta(HttpStatusCode.OK, ListaJson()),
                var c when c.EndsWith("/sugestao-classificacao") => Resposta(HttpStatusCode.OK, SemSugestao),
                _ => Resposta(HttpStatusCode.OK, "[]")
            };
        }));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        Provedores.Add(contexto, contexto.Render<MudPopoverProvider>());
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
