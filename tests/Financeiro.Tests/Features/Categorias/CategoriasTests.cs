using System.Net;
using System.Net.Http.Json;
using Financeiro.Domain.Entities;
using Financeiro.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Financeiro.Tests.Features.Categorias;

public class CategoriasTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CriarCategoriaRaiz_ValidandoSucesso()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var request = new { nome = "Lazer", categoriaPaiId = (Guid?)null };
        var response = await Client.PostAsJsonAsync("/api/categorias", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<CriarResponse>();
        result!.Nome.Should().Be("Lazer");
        result!.CategoriaPaiId.Should().BeNull();
        var categoria = await context.Categorias.SingleAsync();
        categoria.Nome.Should().Be("Lazer");
    }

    [Fact]
    public async Task CriarCategoriaComPai_ValidaFilho()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var pai = new Categoria("Alimentação");
        context.Categorias.Add(pai);
        await context.SaveChangesAsync();
        var request = new { nome = "Supermercado", categoriaPaiId = pai.Id };
        var response = await Client.PostAsJsonAsync("/api/categorias", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<CriarResponse>();
        result!.Nome.Should().Be("Supermercado");
        result!.CategoriaPaiId.Should().Be(pai.Id);
    }

    [Fact]
    public async Task CriarComPaiInativo_DeveRetornarBadRequest()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var pai = new Categoria("Alimentação");
        pai.Desativar();
        context.Categorias.Add(pai);
        await context.SaveChangesAsync();
        var request = new { nome = "Supermercado", categoriaPaiId = pai.Id };
        var response = await Client.PostAsJsonAsync("/api/categorias", request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ListarCategorias_AtivasPorPadrao()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var ativa = new Categoria("Ativa");
        var inativa = new Categoria("Inativa");
        inativa.Desativar();
        context.Categorias.AddRange(ativa, inativa);
        await context.SaveChangesAsync();
        var response = await Client.GetAsync("/api/categorias");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<ListarResponse>>();
        result!.Should().ContainSingle(c => c.Nome == "Ativa");
        result!.Should().NotContain(c => c.Nome == "Inativa");
    }

    [Fact]
    public async Task ListarCategorias_IncluiInativasQuandoParametro()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var ativa = new Categoria("Ativa");
        var inativa = new Categoria("Inativa");
        inativa.Desativar();
        context.Categorias.AddRange(ativa, inativa);
        await context.SaveChangesAsync();
        var response = await Client.GetAsync("/api/categorias?incluirInativas=true");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<List<ListarResponse>>();
        result!.Should().Contain(c => c.Nome == "Ativa");
        result!.Should().Contain(c => c.Nome == "Inativa");
    }

    [Fact]
    public async Task AtualizarRenomear_EntidadeExiste()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var cat = new Categoria("Antigo");
        context.Categorias.Add(cat);
        await context.SaveChangesAsync();
        var request = new { nome = "Novo" };
        var response = await Client.PutAsJsonAsync($"/api/categorias/{cat.Id}", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await context.Categorias.AsNoTracking().SingleAsync();
        updated.Nome.Should().Be("Novo");
    }

    [Fact]
    public async Task DesativarCategoria_EntidadeExiste()
    {
        await ClearDatabaseAsync();
        using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var cat = new Categoria("Teste");
        context.Categorias.Add(cat);
        await context.SaveChangesAsync();
        var response = await Client.DeleteAsync($"/api/categorias/{cat.Id}/desativar");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await context.Categorias.AsNoTracking().SingleAsync();
        refreshed.Ativa.Should().BeFalse();
    }

    private record CriarResponse(Guid Id, string Nome, Guid? CategoriaPaiId, bool Ativa, DateTime CriadaEm);
    private record ListarResponse(Guid Id, string Nome, Guid? CategoriaPaiId, bool Ativa, DateTime CriadaEm);
}
