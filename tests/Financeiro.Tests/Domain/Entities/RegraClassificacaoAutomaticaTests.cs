using Financeiro.Domain.Entities;
using Financeiro.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Domain.Entities;

public class RegraClassificacaoAutomaticaTests
{
    [Fact]
    public void CriarRegra_ComDescricaoValidaNormalizaDescricao()
    {
        // Arrange
        var categoria = new Categoria("Alimentação");

        // Act
        var regra = new RegraClassificacaoAutomatica(
            "  pix   enviado 123456",
            categoria,
            Contexto.Pessoal,
            Pessoa.Eu,
            prioridade: 1);

        // Assert
        regra.DescricaoCorrespondenciaNormalizada.Should().Be("PIX ENVIADO");
        regra.CategoriaId.Should().Be(categoria.Id);
        regra.Ativa.Should().BeTrue();
    }

    [Fact]
    public void CriarRegra_ComDescricaoQueNormalizaParaVazio_LancaArgumentException()
    {
        // Arrange
        var categoria = new Categoria("Alimentação");

        // Act
        var act = () => new RegraClassificacaoAutomatica(
            "!!!",
            categoria,
            Contexto.Pessoal,
            Pessoa.Eu,
            prioridade: 1);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*ao menos uma letra ou número*");
    }

    [Fact]
    public void Reativar_RegraDesativada_DeixaAtivaVerdadeira()
    {
        // Arrange
        var regra = new RegraClassificacaoAutomatica(
            "mercado", new Categoria("Alimentação"), Contexto.Pessoal, Pessoa.Eu, prioridade: 1);
        regra.Desativar();

        // Act
        regra.Reativar();

        // Assert
        regra.Ativa.Should().BeTrue();
    }

    [Fact]
    public void Reativar_RegraJaAtiva_PermaneceAtiva()
    {
        // Arrange
        var regra = new RegraClassificacaoAutomatica(
            "mercado", new Categoria("Alimentação"), Contexto.Pessoal, Pessoa.Eu, prioridade: 1);

        // Act
        regra.Reativar();

        // Assert
        regra.Ativa.Should().BeTrue();
    }

    [Fact]
    public void Desativar_RegraJaInativa_NaoAlteraAtualizadaEm()
    {
        // Arrange
        var regra = new RegraClassificacaoAutomatica(
            "mercado", new Categoria("Alimentação"), Contexto.Pessoal, Pessoa.Eu, prioridade: 1);
        regra.Desativar();
        var antes = regra.AtualizadaEm;
        Thread.Sleep(20);

        // Act
        regra.Desativar();

        // Assert
        regra.Ativa.Should().BeFalse();
        regra.AtualizadaEm.Should().Be(antes);
    }

    [Fact]
    public void Reativar_RegraJaAtiva_NaoAlteraAtualizadaEm()
    {
        // Arrange
        var regra = new RegraClassificacaoAutomatica(
            "mercado", new Categoria("Alimentação"), Contexto.Pessoal, Pessoa.Eu, prioridade: 1);
        var antes = regra.AtualizadaEm;
        Thread.Sleep(20);

        // Act
        regra.Reativar();

        // Assert
        regra.Ativa.Should().BeTrue();
        regra.AtualizadaEm.Should().Be(antes);
    }
}
