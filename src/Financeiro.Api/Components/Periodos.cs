using System.Globalization;

namespace Financeiro.Api.Components;

public static class Periodos
{
    public static string? ValidarIntervalo(DateOnly? inicio, DateOnly? fim) =>
        inicio.HasValue && fim.HasValue && inicio.Value > fim.Value
            ? "A data inicial deve ser igual ou anterior à data final."
            : null;

    public static (DateOnly Inicio, DateOnly Fim) Ultimos30Dias(DateOnly hoje) => (hoje.AddDays(-29), hoje);

    /// <summary>Lê data estritamente em yyyy-MM-dd. Vazio é válido (sem data); texto inválido retorna falso.</summary>
    public static bool TentarLerData(string? valor, out DateOnly? data)
    {
        data = null;
        if (string.IsNullOrEmpty(valor)) return true;
        if (!DateOnly.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return false;
        data = d;
        return true;
    }
}
