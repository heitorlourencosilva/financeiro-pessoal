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

// D-024: transferências/investimentos ficam na fila e a natureza pode ser corrigida ao classificar.
public class ClassificarNaturezaTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    private async Task<(Guid TransacaoId, Guid CategoriaId)> CriarAsync(NaturezaTransacao natureza)
    {
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var conta = new Conta("Nubank", TipoConta.ContaCorrente, null);
        var categoria = new Categoria("Alimentação");
        var transacao = new Transacao(new DateOnly(2024, 10, 10), "TRANSF PIX", new Dinheiro(100m, "BRL"), natureza, conta, Contexto.Pessoal, Pessoa.Eu);
        context.AddRange(conta, categoria, transacao);
        await context.SaveChangesAsync();
        return (transacao.Id, categoria.Id);
    }

    private async Task<NaturezaTransacao> NaturezaPersistidaAsync(Guid id)
    {
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        return (await context.Transacoes.AsNoTracking().SingleAsync(t => t.Id == id)).Natureza;
    }

    [Fact]
    public async Task Classificar_ComNatureza_AlteraNaturezaPersistidaERespostaReflete()
    {
        await ClearDatabaseAsync();
        var (id, categoriaId) = await CriarAsync(NaturezaTransacao.Transferencia);

        var response = await Client.PutAsJsonAsync($"/api/transacoes/{id}/classificar",
            new { categoriaId, contexto = (int)Contexto.Pessoal, pessoa = (int)Pessoa.Eu, natureza = (int)NaturezaTransacao.Despesa });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<TransacaoResponse>();
        result!.Natureza.Should().Be(NaturezaTransacao.Despesa);
        (await NaturezaPersistidaAsync(id)).Should().Be(NaturezaTransacao.Despesa);
    }

    [Fact]
    public async Task Classificar_SemNatureza_MantemNaturezaAtual()
    {
        await ClearDatabaseAsync();
        var (id, categoriaId) = await CriarAsync(NaturezaTransacao.Transferencia);

        var response = await Client.PutAsJsonAsync($"/api/transacoes/{id}/classificar",
            new { categoriaId, contexto = (int)Contexto.Pessoal, pessoa = (int)Pessoa.Eu });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TransacaoResponse>())!.Natureza.Should().Be(NaturezaTransacao.Transferencia);
        (await NaturezaPersistidaAsync(id)).Should().Be(NaturezaTransacao.Transferencia);
    }

    [Fact]
    public async Task Classificar_NaturezaInvalida_RetornaBadRequestESemAlterar()
    {
        await ClearDatabaseAsync();
        var (id, categoriaId) = await CriarAsync(NaturezaTransacao.Transferencia);

        var response = await Client.PutAsJsonAsync($"/api/transacoes/{id}/classificar",
            new { categoriaId, contexto = (int)Contexto.Pessoal, pessoa = (int)Pessoa.Eu, natureza = 99 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await NaturezaPersistidaAsync(id)).Should().Be(NaturezaTransacao.Transferencia);
    }

    [Fact]
    public async Task Transferencia_AparecePendente_ClassificadaComoDespesa_SaiDaFilaEContaNoRelatorio()
    {
        await ClearDatabaseAsync();
        var (id, categoriaId) = await CriarAsync(NaturezaTransacao.Transferencia);

        var antes = await Client.GetFromJsonAsync<TransacaoResponse[]>("/api/transacoes/pendentes");
        antes!.Select(t => t.Id).Should().Contain(id);

        var response = await Client.PutAsJsonAsync($"/api/transacoes/{id}/classificar",
            new { categoriaId, contexto = (int)Contexto.Pessoal, pessoa = (int)Pessoa.Eu, natureza = (int)NaturezaTransacao.Despesa });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var depois = await Client.GetFromJsonAsync<TransacaoResponse[]>("/api/transacoes/pendentes");
        depois!.Should().BeEmpty();

        var relatorio = await Client.GetFromJsonAsync<RelatorioPorContaResponse>("/api/relatorios/por-conta");
        var linha = relatorio!.Linhas.Single(l => l.ContaNome == "Nubank");
        linha.TotalDespesas.Should().Be(100m);
        linha.SaldoPeriodo.Should().Be(-100m);
    }
}
