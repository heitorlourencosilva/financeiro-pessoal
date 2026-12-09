namespace Financeiro.Api.Components;

public static class Periodos
{
    public static string? ValidarIntervalo(DateOnly? inicio, DateOnly? fim) =>
        inicio.HasValue && fim.HasValue && inicio.Value > fim.Value
            ? "A data inicial deve ser igual ou anterior à data final."
            : null;

    public static (DateOnly Inicio, DateOnly Fim) Ultimos30Dias(DateOnly hoje) => (hoje.AddDays(-29), hoje);
}
