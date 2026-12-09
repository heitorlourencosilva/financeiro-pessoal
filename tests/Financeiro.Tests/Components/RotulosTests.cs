using Financeiro.Api.Components;
using Financeiro.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Components;

// Helper de apresentação: rótulos em português para enums (nunca o nome cru do enum na UI).
public class RotulosTests
{
    [Theory]
    [InlineData(NaturezaTransacao.Receita, "Receita")]
    [InlineData(NaturezaTransacao.Despesa, "Despesa")]
    [InlineData(NaturezaTransacao.Transferencia, "Transferência")]
    [InlineData(NaturezaTransacao.Investimento, "Investimento")]
    public void Natureza_RetornaRotuloEmPortugues(NaturezaTransacao valor, string esperado) =>
        valor.Rotulo().Should().Be(esperado);

    [Theory]
    [InlineData(TipoConta.ContaCorrente, "Conta corrente")]
    [InlineData(TipoConta.Poupanca, "Poupança")]
    [InlineData(TipoConta.CartaoCredito, "Cartão de crédito")]
    [InlineData(TipoConta.CarteiraDigital, "Carteira digital")]
    [InlineData(TipoConta.Investimento, "Investimento")]
    [InlineData(TipoConta.Outro, "Outro")]
    public void TipoConta_RetornaRotuloEmPortugues(TipoConta valor, string esperado) =>
        valor.Rotulo().Should().Be(esperado);

    [Theory]
    [InlineData(Contexto.Pessoal, "Pessoal")]
    [InlineData(Contexto.Familiar, "Familiar")]
    [InlineData(Contexto.YouTube, "YouTube")]
    [InlineData(Contexto.Blog, "Blog")]
    [InlineData(Contexto.Site, "Site")]
    [InlineData(Contexto.Investimentos, "Investimentos")]
    [InlineData(Contexto.Outro, "Outro")]
    public void Contexto_RetornaRotuloEmPortugues(Contexto valor, string esperado) =>
        valor.Rotulo().Should().Be(esperado);

    [Theory]
    [InlineData(Pessoa.Eu, "Eu")]
    [InlineData(Pessoa.Conjuge, "Cônjuge")]
    [InlineData(Pessoa.Filho, "Filho")]
    [InlineData(Pessoa.Outro, "Outro")]
    public void Pessoa_RetornaRotuloEmPortugues(Pessoa valor, string esperado) =>
        valor.Rotulo().Should().Be(esperado);

    [Fact]
    public void TodosOsValoresDosEnumsPossuemTesteDeRotulo()
    {
        Enum.GetValues<NaturezaTransacao>().Should().HaveCount(4);
        Enum.GetValues<TipoConta>().Should().HaveCount(6);
        Enum.GetValues<Contexto>().Should().HaveCount(7);
        Enum.GetValues<Pessoa>().Should().HaveCount(4);
    }
}
