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

    [Theory]
    [InlineData(nameof(NaturezaTransacao.Despesa), "Despesa")]
    [InlineData(nameof(NaturezaTransacao.Transferencia), "Transferência")]
    public void DeNome_Natureza_NomeValidoRetornaRotulo(string nome, string esperado) =>
        Rotulos.DeNome<NaturezaTransacao>(nome).Should().Be(esperado);

    [Fact]
    public void DeNome_TipoConta_NomeValidoRetornaRotulo() =>
        Rotulos.DeNome<TipoConta>(nameof(TipoConta.CartaoCredito)).Should().Be(TipoConta.CartaoCredito.Rotulo());

    [Fact]
    public void DeNome_Contexto_NomeValidoRetornaRotulo() =>
        Rotulos.DeNome<Contexto>(nameof(Contexto.YouTube)).Should().Be(Contexto.YouTube.Rotulo());

    [Fact]
    public void DeNome_Pessoa_NomeValidoRetornaRotulo() =>
        Rotulos.DeNome<Pessoa>(nameof(Pessoa.Conjuge)).Should().Be("Cônjuge");

    [Fact]
    public void DeNome_TodosOsMembrosDeCadaEnum_BatemComRotulo()
    {
        foreach (var v in Enum.GetValues<NaturezaTransacao>())
            Rotulos.DeNome<NaturezaTransacao>(v.ToString()).Should().Be(v.Rotulo());
        foreach (var v in Enum.GetValues<TipoConta>())
            Rotulos.DeNome<TipoConta>(v.ToString()).Should().Be(v.Rotulo());
        foreach (var v in Enum.GetValues<Contexto>())
            Rotulos.DeNome<Contexto>(v.ToString()).Should().Be(v.Rotulo());
        foreach (var v in Enum.GetValues<Pessoa>())
            Rotulos.DeNome<Pessoa>(v.ToString()).Should().Be(v.Rotulo());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void DeNome_NuloOuVazio_RetornaVazio(string? nome) =>
        Rotulos.DeNome<NaturezaTransacao>(nome).Should().BeEmpty();

    [Fact]
    public void DeNome_NomeDesconhecido_RetornaOProprioTexto() =>
        Rotulos.DeNome<Pessoa>("Desconhecido").Should().Be("Desconhecido");

    [Theory]
    [InlineData("99")]
    [InlineData("-1")]
    public void DeNome_NumeroQueNaoEMembro_RetornaOProprioTexto(string nome) =>
        Rotulos.DeNome<NaturezaTransacao>(nome).Should().Be(nome);

    [Fact]
    public void TodosOsValoresDosEnumsPossuemTesteDeRotulo()
    {
        Enum.GetValues<NaturezaTransacao>().Should().HaveCount(4);
        Enum.GetValues<TipoConta>().Should().HaveCount(6);
        Enum.GetValues<Contexto>().Should().HaveCount(7);
        Enum.GetValues<Pessoa>().Should().HaveCount(4);
    }
}
