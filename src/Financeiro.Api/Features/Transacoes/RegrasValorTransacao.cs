using FluentValidation;

namespace Financeiro.Features.Transacoes;

public static class RegrasValorTransacao
{
    // Máximo de numeric(18,2) (HasPrecision(18,2) no FinanceiroDbContext).
    public const decimal ValorMaximo = 9999999999999999.99m;

    public static IRuleBuilderOptions<T, decimal> ValorDeTransacaoValido<T>(this IRuleBuilder<T, decimal> rule)
        => rule
            .GreaterThan(0).WithMessage("O valor deve ser maior que zero.")
            .Must(v => decimal.Round(v, 2) == v).WithMessage("O valor deve ter no máximo 2 casas decimais.")
            .LessThanOrEqualTo(ValorMaximo).WithMessage("O valor deve ser no máximo 9.999.999.999.999.999,99.");
}
