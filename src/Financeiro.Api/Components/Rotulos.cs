using Financeiro.Domain.Enums;

namespace Financeiro.Api.Components;

/// <summary>Rótulos em português para exibição de enums na interface.</summary>
public static class Rotulos
{
    public static string Rotulo(this NaturezaTransacao valor) => valor switch
    {
        NaturezaTransacao.Receita => "Receita",
        NaturezaTransacao.Despesa => "Despesa",
        NaturezaTransacao.Transferencia => "Transferência",
        NaturezaTransacao.Investimento => "Investimento",
        _ => valor.ToString()
    };

    public static string Rotulo(this TipoConta valor) => valor switch
    {
        TipoConta.ContaCorrente => "Conta corrente",
        TipoConta.Poupanca => "Poupança",
        TipoConta.CartaoCredito => "Cartão de crédito",
        TipoConta.CarteiraDigital => "Carteira digital",
        TipoConta.Investimento => "Investimento",
        TipoConta.Outro => "Outro",
        _ => valor.ToString()
    };

    public static string Rotulo(this Contexto valor) => valor switch
    {
        Contexto.Pessoal => "Pessoal",
        Contexto.Familiar => "Familiar",
        Contexto.YouTube => "YouTube",
        Contexto.Blog => "Blog",
        Contexto.Site => "Site",
        Contexto.Investimentos => "Investimentos",
        Contexto.Outro => "Outro",
        _ => valor.ToString()
    };

    public static string Rotulo(this Pessoa valor) => valor switch
    {
        Pessoa.Eu => "Eu",
        Pessoa.Conjuge => "Cônjuge",
        Pessoa.Filho => "Filho",
        Pessoa.Outro => "Outro",
        _ => valor.ToString()
    };
}
