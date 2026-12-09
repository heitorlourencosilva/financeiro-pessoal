using System.Net;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Features;

public class PaginasEstaticasTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task RotaDePaginaInexistente_Retorna404ComHtmlDoLayout()
    {
        var response = await Client.GetAsync("/pagina-que-nao-existe");
        var corpo = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("text/html");
        corpo.Should().Contain("Financeiro pessoal");
        corpo.Should().Contain("Página não encontrada");
        corpo.Should().MatchRegex("<a[^>]*href=\"/\"[^>]*>\\s*Voltar para o início");
    }

    [Fact]
    public async Task PaginaDeErro_Codigo400_MostraMensagemGenericaComCodigo()
    {
        var response = await Client.GetAsync("/erro/400");
        var corpo = await response.Content.ReadAsStringAsync();

        corpo.Should().Contain("Não foi possível abrir esta página");
        corpo.Should().Contain("código 400");
        corpo.Should().NotContain("Página não encontrada");
        corpo.Should().MatchRegex("<a[^>]*href=\"/\"[^>]*>\\s*Voltar para o início");
    }

    [Fact]
    public async Task PaginaDeErro_Codigo404_MostraPaginaNaoEncontrada()
    {
        var response = await Client.GetAsync("/erro/404");
        var corpo = await response.Content.ReadAsStringAsync();

        corpo.Should().Contain("Página não encontrada");
        corpo.Should().NotContain("Não foi possível abrir esta página");
    }

    [Fact]
    public async Task RotaDeApiInexistente_Retorna404SemHtml()
    {
        var response = await Client.GetAsync("/api/rota-que-nao-existe");
        var corpo = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().NotBe("text/html");
        corpo.Should().NotContain("<html");
    }

    [Fact]
    public async Task ApiDeTransacaoInexistente_Retorna404SemHtml()
    {
        var id = Guid.NewGuid();

        var get = await Client.GetAsync($"/api/transacoes/{id}");
        var corpoGet = await get.Content.ReadAsStringAsync();

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        get.Content.Headers.ContentType?.MediaType.Should().NotBe("text/html");
        corpoGet.Should().NotContain("<html");
    }

    [Fact]
    public async Task Home_TemUmUnicoMainComIdConteudo()
    {
        var corpo = await Client.GetStringAsync("/");

        System.Text.RegularExpressions.Regex.Matches(corpo, "<main\\b").Should().HaveCount(1);
        corpo.Should().MatchRegex("<main[^>]*id=\"conteudo\"");
    }

    [Fact]
    public async Task Home_TemLinkDePularAntesDoMain()
    {
        var corpo = await Client.GetStringAsync("/");

        var link = corpo.IndexOf("<a href=\"#conteudo\"", StringComparison.Ordinal);
        link.Should().BeGreaterThanOrEqualTo(0);
        corpo.Should().MatchRegex("<a href=\"#conteudo\"[^>]*>\\s*Pular para o conteúdo");
        link.Should().BeLessThan(corpo.IndexOf("<main", StringComparison.Ordinal));
    }
}
