using System.Net;
using System.Net.Http.Json;
using Financeiro.Domain.Entities;
using Financeiro.Features.Categorias;
using Financeiro.Features.Tags;
using Financeiro.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Financeiro.Tests.Features.Transacoes;

public class OpcoesFiltrosTransacoesTests(PostgresFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task ListarCategorias_RetornaApenasCategoriasAtivas()
    {
        await ClearDatabaseAsync();
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var ativa = new Categoria("Alimentação");
        var inativa = new Categoria("Viagem");
        inativa.Desativar();
        context.Categorias.AddRange(ativa, inativa);
        await context.SaveChangesAsync();

        var response = await Client.GetAsync("/api/categorias");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ListarCategoriaResponse[]>();
        result.Should().ContainSingle();
        result![0].Nome.Should().Be("Alimentação");
    }

    [Fact]
    public async Task ListarTags_RetornaTagsOrdenadasPorNome()
    {
        await ClearDatabaseAsync();
        await using var scope = CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        context.Tags.AddRange(new Tag("viagem"), new Tag("casa"));
        await context.SaveChangesAsync();

        var response = await Client.GetAsync("/api/tags");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ListarTagResponse[]>();
        result!.Select(tag => tag.Nome).Should().ContainInOrder("casa", "viagem");
    }

    [Fact]
    public async Task CriarTag_ComNomeValido_RetornaOkENomeNormalizado()
    {
        // Arrange
        await ClearDatabaseAsync();
        var request = new { Nome = "  Viagem  " };

        // Act
        var response = await Client.PostAsJsonAsync("/api/tags", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<CriarTagResponse>();
        result.Should().NotBeNull();
        result!.Id.Should().NotBeEmpty();
        result.Nome.Should().Be("viagem");
    }

    [Fact]
    public async Task CriarTag_ComNomeVazio_RetornaErroDeValidacao()
    {
        // Arrange
        await ClearDatabaseAsync();
        var request = new { Nome = "   " };

        // Act
        var response = await Client.PostAsJsonAsync("/api/tags", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await using var assertScope = CreateAsyncScope();
        var assertContext = assertScope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(assertContext.Tags))
            .Should().Be(0);
    }

    [Fact]
    public async Task CriarTag_ComNomeDuplicadoNormalizado_RetornaConflito()
    {
        // Arrange
        await ClearDatabaseAsync();
        await using (var scope = CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
            context.Tags.Add(new Tag("viagem"));
            await context.SaveChangesAsync();
        }

        // Act
        var response = await Client.PostAsJsonAsync("/api/tags", new { Nome = "  VIAGEM  " });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        await using var assertScope = CreateAsyncScope();
        var assertContext = assertScope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(assertContext.Tags))
            .Should().Be(1);
    }

    public record CriarTagResponse(Guid Id, string Nome, DateTime CriadaEm);
    public record ListarCategoriaResponse(Guid Id, string Nome, Guid? CategoriaPaiId);
    public record ListarTagResponse(Guid Id, string Nome);
}
