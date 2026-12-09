using Microsoft.Extensions.Localization;
using MudBlazor;
using MudBlazor.Services;

namespace Financeiro.Api.Components;

public static class MudBlazorPtBr
{
    public static IServiceCollection AddMudServicesPtBr(this IServiceCollection services)
    {
        services.AddMudServices();
        services.AddTransient<MudLocalizer, MudLocalizerPtBr>();
        return services;
    }

    private sealed class MudLocalizerPtBr : MudLocalizer
    {
        private static readonly Dictionary<string, string> Traducoes = new()
        {
            ["MudTablePager_FirstPage"] = "Primeira página",
            ["MudTablePager_PreviousPage"] = "Página anterior",
            ["MudTablePager_NextPage"] = "Próxima página",
            ["MudTablePager_LastPage"] = "Última página"
        };

        public override LocalizedString this[string key] =>
            Traducoes.TryGetValue(key, out var texto)
                ? new LocalizedString(key, texto, resourceNotFound: false)
                : base[key];
    }
}
