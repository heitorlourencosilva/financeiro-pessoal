using System.Globalization;
using Financeiro.Api.Components;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Components;

public sealed class PeriodosTests
{
    private const string Mensagem = "A data inicial deve ser igual ou anterior à data final.";

    [Fact]
    public void ValidarIntervalo_InicioMaiorQueFim_RetornaMensagem()
    {
        var erro = Periodos.ValidarIntervalo(new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 10));

        erro.Should().Be(Mensagem);
    }

    [Fact]
    public void ValidarIntervalo_InicioMenorQueFim_RetornaNulo() =>
        Periodos.ValidarIntervalo(new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 20)).Should().BeNull();

    [Fact]
    public void ValidarIntervalo_DatasIguais_RetornaNulo() =>
        Periodos.ValidarIntervalo(new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 10)).Should().BeNull();

    [Fact]
    public void ValidarIntervalo_SemInicio_RetornaNulo() =>
        Periodos.ValidarIntervalo(null, new DateOnly(2026, 11, 10)).Should().BeNull();

    [Fact]
    public void ValidarIntervalo_SemFim_RetornaNulo() =>
        Periodos.ValidarIntervalo(new DateOnly(2026, 11, 10), null).Should().BeNull();

    [Fact]
    public void ValidarIntervalo_SemNenhuma_RetornaNulo() =>
        Periodos.ValidarIntervalo(null, null).Should().BeNull();

    [Fact]
    public void Ultimos30Dias_RetornaHojeMenos29DiasAteHoje()
    {
        var (inicio, fim) = Periodos.Ultimos30Dias(new DateOnly(2026, 12, 9));

        inicio.Should().Be(new DateOnly(2026, 11, 10));
        fim.Should().Be(new DateOnly(2026, 12, 9));
    }

    [Fact]
    public void Ultimos30Dias_CruzandoAno_Retorna30DiasInclusivos()
    {
        var (inicio, fim) = Periodos.Ultimos30Dias(new DateOnly(2027, 1, 10));

        inicio.Should().Be(new DateOnly(2026, 12, 12));
        fim.Should().Be(new DateOnly(2027, 1, 10));
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    [InlineData("")]
    public void TentarLerData_FormatoIso_LeIndependenteDaCultura(string cultura)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultura);

            Periodos.TentarLerData("2026-03-05", out var data).Should().BeTrue();

            data.Should().Be(new DateOnly(2026, 3, 5));
        }
        finally { CultureInfo.CurrentCulture = original; }
    }

    [Theory]
    [InlineData("pt-BR", "05/03/2026")]
    [InlineData("en-US", "03/05/2026")]
    [InlineData("pt-BR", "2026-13-01")]
    [InlineData("pt-BR", "2026-02-30")]
    [InlineData("pt-BR", "abc")]
    [InlineData("pt-BR", "2026-3-5")]
    public void TentarLerData_FormatoNaoIsoOuInvalido_RetornaFalso(string cultura, string valor)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultura);

            Periodos.TentarLerData(valor, out var data).Should().BeFalse();

            data.Should().BeNull();
        }
        finally { CultureInfo.CurrentCulture = original; }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void TentarLerData_NuloOuVazio_ValidoSemData(string? valor)
    {
        Periodos.TentarLerData(valor, out var data).Should().BeTrue();

        data.Should().BeNull();
    }
}
