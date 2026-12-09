using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Financeiro.Domain.Entities;
using Financeiro.Domain.Enums;
using Financeiro.Domain.ValueObjects;
using Financeiro.Features.Transacoes;
using Financeiro.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Financeiro.Tests.Features.Transacoes;

/// <summary>
/// Limites do valor em POST/PUT /api/transacoes: no máximo 2 casas decimais e
/// no máximo 9.999.999.999.999.999,99 (numeric(18,2)). Reproduz HTTP 500 / arredondamento silencioso.
/// </summary>
public class LimitesValorTransacaoTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    private const string MensagemCasas = "O valor deve ter no máximo 2 casas decimais.";
    private const string MensagemMaximo = "O valor deve ser no máximo 9.999.999.999.999.999,99.";
    private const decimal ValorMaximo = 9999999999999999.99m;

    public static TheoryData<decimal, string> ValoresInvalidos => new()
    {
        { 0.001m, MensagemCasas },
        { 1234567890123.456m, MensagemCasas },
        { 99999999999999999m, MensagemMaximo },
        { 10000000000000000.00m, MensagemMaximo },
    };

    public static TheoryData<decimal> ValoresValidos => new() { 0.01m, ValorMaximo };

    [Theory]
    [MemberData(nameof(ValoresInvalidos))]
    public async Task Criar_ValorForaDosLimites_RetornaBadRequestNoCampoValor(decimal valor, string mensagem)
    {
        // Arrange
        await ClearDatabaseAsync();
        var contaId = await CriarContaAsync();
        var request = new Criar.FeatureRequest(
            new DateOnly(2024, 10, 15), "Teste", valor, NaturezaTransacao.Despesa, contaId);

        // Act
        var response = await Client.PostAsJsonAsync("/api/transacoes", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrosDoCampoValorAsync(response)).Should().Contain(mensagem);
    }

    [Theory]
    [MemberData(nameof(ValoresValidos))]
    public async Task Criar_ValorNoLimiteAceito_RetornaSucesso(decimal valor)
    {
        // Arrange
        await ClearDatabaseAsync();
        var contaId = await CriarContaAsync();
        var request = new Criar.FeatureRequest(
            new DateOnly(2024, 10, 15), "Teste", valor, NaturezaTransacao.Despesa, contaId);

        // Act
        var response = await Client.PostAsJsonAsync("/api/transacoes", request);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        var result = await response.Content.ReadFromJsonAsync<TransacaoResponse>();
        result!.Valor.Should().Be(valor);
    }

    [Theory]
    [MemberData(nameof(ValoresInvalidos))]
    public async Task Atualizar_ValorForaDosLimites_RetornaBadRequestNoCampoValor(decimal valor, string mensagem)
    {
        // Arrange
        await ClearDatabaseAsync();
        var (contaId, transacaoId) = await CriarTransacaoAsync();
        var request = NovoPut(valor, contaId);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/transacoes/{transacaoId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrosDoCampoValorAsync(response)).Should().Contain(mensagem);
    }

    [Theory]
    [MemberData(nameof(ValoresValidos))]
    public async Task Atualizar_ValorNoLimiteAceito_RetornaSucesso(decimal valor)
    {
        // Arrange
        await ClearDatabaseAsync();
        var (contaId, transacaoId) = await CriarTransacaoAsync();
        var request = NovoPut(valor, contaId);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/transacoes/{transacaoId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TransacaoResponse>();
        result!.Valor.Should().Be(valor);
    }

    private static Atualizar.FeatureRequest NovoPut(decimal valor, Guid contaId) => new(
        new DateOnly(2024, 10, 15), "Teste", valor, NaturezaTransacao.Despesa, contaId,
        Contexto.Pessoal, Pessoa.Eu, null);

    private async Task<Guid> CriarContaAsync()
    {
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var conta = new Conta("Nubank", TipoConta.ContaCorrente, null);
        context.Contas.Add(conta);
        await context.SaveChangesAsync();
        return conta.Id;
    }

    private async Task<(Guid ContaId, Guid TransacaoId)> CriarTransacaoAsync()
    {
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var conta = new Conta("Nubank", TipoConta.ContaCorrente, null);
        context.Contas.Add(conta);
        var transacao = new Transacao(
            new DateOnly(2024, 10, 15), "Teste", new Dinheiro(100m, "BRL"),
            NaturezaTransacao.Despesa, conta, Contexto.Pessoal, Pessoa.Eu);
        context.Transacoes.Add(transacao);
        await context.SaveChangesAsync();
        return (conta.Id, transacao.Id);
    }

    private static async Task<string[]> ErrosDoCampoValorAsync(HttpResponseMessage response)
    {
        var corpo = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(corpo);
        return json.RootElement.GetProperty("errors").EnumerateArray()
            .Where(e => string.Equals(e.GetProperty("name").GetString(), "valor", StringComparison.OrdinalIgnoreCase))
            .Select(e => e.GetProperty("reason").GetString()!)
            .ToArray();
    }
}
