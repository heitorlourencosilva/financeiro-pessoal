using System.Net;
using System.Text;
using Bunit;
using Financeiro.Api.Components.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class NovaTransacaoBlazorTests
{
    private static readonly Guid ContaId = Guid.Parse("d4444444-4444-4444-4444-444444444444");

    [Fact]
    public async Task NovaTransacao_Erro400ComDuasMensagensMostraAsDuas()
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Post
            ? Resposta(HttpStatusCode.BadRequest,
                """{"type":"x","title":"Bad Request","status":400,"detail":"A data não pode ser futura.","errors":[{"name":"data","reason":"A data não pode ser futura."},{"name":"descricao","reason":"A descrição excede 200 caracteres."}]}""")
            : Resposta(HttpStatusCode.OK, ContasJson));
        var corte = contexto.Render<NovaTransacao>();

        await corte.InvokeAsync(async () =>
        {
            await corte.FindComponents<MudTextField<string>>().First(c => c.Instance.Label == "Descrição")
                .Instance.ValueChanged.InvokeAsync("Compra");
            await corte.FindComponents<MudNumericField<decimal>>().Single()
                .Instance.ValueChanged.InvokeAsync(10m);
            await corte.FindComponents<MudSelect<string>>().First(c => c.Instance.Label == "Conta")
                .Instance.ValueChanged.InvokeAsync(ContaId.ToString());
        });
        corte.FindAll("button").Single(b => b.TextContent.Contains("Criar transação", StringComparison.Ordinal)).Click();

        corte.WaitForAssertion(() =>
        {
            var alerta = corte.Find("[role=alert]").TextContent;
            alerta.Should().Contain("A data não pode ser futura.");
            alerta.Should().Contain("A descrição excede 200 caracteres.");
        });
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().Contain(r => r.Method == HttpMethod.Post && r.Path == "/api/transacoes");
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    public async Task NovaTransacao_ValorApagadoOuZeroNaoViraUmCentavoENaoEnviaPost(string digitado)
    {
        await using var contexto = CriarContexto(request => request.Method == HttpMethod.Post
            ? Resposta(HttpStatusCode.Created, "{}")
            : Resposta(HttpStatusCode.OK, ContasJson));
        var corte = contexto.Render<NovaTransacao>();

        await corte.InvokeAsync(async () =>
        {
            await corte.FindComponents<MudTextField<string>>().First(c => c.Instance.Label == "Descrição")
                .Instance.ValueChanged.InvokeAsync("Compra");
            await corte.FindComponents<MudSelect<string>>().First(c => c.Instance.Label == "Conta")
                .Instance.ValueChanged.InvokeAsync(ContaId.ToString());
        });
        var campo = corte.FindComponent<MudNumericField<decimal>>();
        await corte.InvokeAsync(() => campo.Find("input").Change(digitado));
        await corte.InvokeAsync(() => campo.Find("input").Blur());

        (corte.FindComponent<MudNumericField<decimal>>().Find("input").GetAttribute("value") ?? "")
            .Should().NotContain("0,01", "valor apagado ou 0 não pode virar 0,01 ao sair do campo");

        corte.FindAll("button").Single(b => b.TextContent.Contains("Criar transação", StringComparison.Ordinal)).Click();

        corte.WaitForAssertion(() => corte.Markup.Should().Contain("O valor deve ser maior que zero"));
        contexto.Services.GetRequiredService<RecordingHttpMessageHandler>()
            .Requests.Should().NotContain(r => r.Method == HttpMethod.Post,
                "valor <= 0 não pode ser enviado (nem como 0,01)");
    }

    private const string ContasJson =
        """[{"id":"d4444444-4444-4444-4444-444444444444","nome":"Conta ativa","tipo":1,"instituicao":null,"ativa":true,"criadaEm":"2026-01-01T00:00:00Z"}]""";

    private static BunitContext CriarContexto(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var contexto = new BunitContext();
        contexto.JSInterop.Mode = JSRuntimeMode.Loose;
        contexto.Services.AddMudServices();
        contexto.Services.AddSingleton(new RecordingHttpMessageHandler(responder));
        contexto.Services.AddSingleton<IHttpClientFactory, RecordingHttpClientFactory>();
        contexto.Render<MudPopoverProvider>();
        contexto.Render<MudSnackbarProvider>();
        return contexto;
    }

    private static HttpResponseMessage Resposta(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
