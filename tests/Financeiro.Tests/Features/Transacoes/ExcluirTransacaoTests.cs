using System.Net;
using System.Net.Http.Json;
using Financeiro.Domain.Entities;
using Financeiro.Domain.Enums;
using Financeiro.Domain.ValueObjects;
using Financeiro.Features.Relatorios.PorConta;
using Financeiro.Features.Transacoes;
using Financeiro.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Financeiro.Tests.Features.Transacoes;

public class ExcluirTransacaoTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Excluir_TransacaoExistente_Retorna204ESomeDeObterListarEPendentes()
    {
        // Arrange
        await ClearDatabaseAsync();
        var transacao = await CriarTransacaoAsync("Mercado", 100m, NaturezaTransacao.Despesa);

        // Act
        var response = await Client.DeleteAsync($"/api/transacoes/{transacao.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.GetAsync($"/api/transacoes/{transacao.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var lista = await (await Client.GetAsync("/api/transacoes")).Content.ReadFromJsonAsync<TransacaoResponse[]>();
        lista!.Should().NotContain(t => t.Id == transacao.Id);

        var pendentes = await (await Client.GetAsync("/api/transacoes/pendentes")).Content.ReadFromJsonAsync<TransacaoResponse[]>();
        pendentes!.Should().NotContain(t => t.Id == transacao.Id);

        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        (await context.Transacoes.AsNoTracking().AnyAsync(t => t.Id == transacao.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Excluir_ApenasATransacaoIndicada_MantemAsDemais()
    {
        await ClearDatabaseAsync();
        var excluida = await CriarTransacaoAsync("Mercado", 100m, NaturezaTransacao.Despesa);
        var mantida = await CriarTransacaoAsync("Padaria", 20m, NaturezaTransacao.Despesa);

        var response = await Client.DeleteAsync($"/api/transacoes/{excluida.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.GetAsync($"/api/transacoes/{mantida.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Excluir_TransacaoComTags_ExcluiETagsContinuamExistindo()
    {
        // Arrange
        await ClearDatabaseAsync();
        Guid transacaoId;
        Guid tagId;
        await using (var scope = CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
            var conta = new Conta("Nubank", TipoConta.ContaCorrente, null);
            var categoria = new Categoria("Alimentação", null);
            var tag = new Tag("Viagem");
            context.Contas.Add(conta);
            context.Categorias.Add(categoria);
            context.Tags.Add(tag);
            var transacao = new Transacao(new DateOnly(2024, 10, 15), "Hotel", new Dinheiro(500m, "BRL"),
                NaturezaTransacao.Despesa, conta, Contexto.Pessoal, Pessoa.Eu);
            transacao.Classificar(categoria, Contexto.Pessoal, Pessoa.Eu, [tag]);
            context.Transacoes.Add(transacao);
            await context.SaveChangesAsync();
            transacaoId = transacao.Id;
            tagId = tag.Id;
        }

        // Act
        var response = await Client.DeleteAsync($"/api/transacoes/{transacaoId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await using var verificacao = CreateAsyncScope();
        var ctx = verificacao.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        (await ctx.Transacoes.AsNoTracking().AnyAsync(t => t.Id == transacaoId)).Should().BeFalse();
        (await ctx.Tags.AsNoTracking().AnyAsync(t => t.Id == tagId)).Should().BeTrue();
    }

    [Fact]
    public async Task Excluir_IdInexistente_RetornaNotFound()
    {
        await ClearDatabaseAsync();

        var response = await Client.DeleteAsync($"/api/transacoes/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Excluir_TransacaoExcluida_NaoEntraNoRelatorioPorConta()
    {
        // Arrange
        await ClearDatabaseAsync();
        await CriarTransacaoAsync("Salário", 5000m, NaturezaTransacao.Receita);
        var despesa = await CriarTransacaoAsync("Mercado", 300m, NaturezaTransacao.Despesa);

        // Act
        var response = await Client.DeleteAsync($"/api/transacoes/{despesa.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var relatorio = await (await Client.GetAsync("/api/relatorios/por-conta"))
            .Content.ReadFromJsonAsync<RelatorioPorContaResponse>();
        relatorio!.Total.TotalReceitas.Should().Be(5000m);
        relatorio.Total.TotalDespesas.Should().Be(0m);
        relatorio.Total.SaldoPeriodo.Should().Be(5000m);
    }

    private async Task<Transacao> CriarTransacaoAsync(string descricao, decimal valor, NaturezaTransacao natureza)
    {
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var conta = await context.Contas.FirstOrDefaultAsync();
        if (conta is null)
        {
            conta = new Conta("Nubank", TipoConta.ContaCorrente, null);
            context.Contas.Add(conta);
        }

        var transacao = new Transacao(new DateOnly(2024, 10, 15), descricao, new Dinheiro(valor, "BRL"),
            natureza, conta, Contexto.Pessoal, Pessoa.Eu);
        context.Transacoes.Add(transacao);
        await context.SaveChangesAsync();
        return transacao;
    }
}
