using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Features.Relatorios;

public class ValidacaoPeriodoTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    private const string MensagemEsperada = "dataInicio não pode ser maior que dataFim.";

    public static TheoryData<string> Endpoints => new()
    {
        "/api/relatorios/composicao",
        "/api/relatorios/por-conta",
        "/api/transacoes"
    };

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Consultar_DataInicioMaiorQueDataFim_RetornaBadRequestComMensagem(string endpoint)
    {
        // Arrange
        await ClearDatabaseAsync();

        // Act
        var response = await Client.GetAsync($"{endpoint}?dataInicio=2024-10-20&dataFim=2024-10-10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var corpo = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(corpo);
        var mensagens = json.RootElement.GetProperty("errors")
            .EnumerateArray().Select(e => e.GetProperty("reason").GetString()).ToList();
        mensagens.Should().Contain(MensagemEsperada);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Consultar_DatasIguais_RetornaOk(string endpoint)
    {
        await ClearDatabaseAsync();

        var response = await Client.GetAsync($"{endpoint}?dataInicio=2024-10-10&dataFim=2024-10-10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Consultar_ApenasDataInicio_RetornaOk(string endpoint)
    {
        await ClearDatabaseAsync();

        var response = await Client.GetAsync($"{endpoint}?dataInicio=2024-10-10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Consultar_ApenasDataFim_RetornaOk(string endpoint)
    {
        await ClearDatabaseAsync();

        var response = await Client.GetAsync($"{endpoint}?dataFim=2024-10-10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
