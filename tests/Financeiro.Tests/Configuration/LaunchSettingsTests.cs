using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Configuration;

public sealed class LaunchSettingsTests
{
    [Fact]
    public void PerfilPadraoDefineAmbienteDevelopment()
    {
        var caminho = Path.Combine(
            AppContext.BaseDirectory,
            "Configuration",
            "launchSettings.json");
        using var documento = JsonDocument.Parse(File.ReadAllText(caminho));

        var perfil = documento.RootElement
            .GetProperty("profiles")
            .GetProperty("Financeiro.Api");

        perfil.GetProperty("commandName").GetString().Should().Be("Project");
        perfil.GetProperty("environmentVariables")
            .GetProperty("ASPNETCORE_ENVIRONMENT")
            .GetString()
            .Should()
            .Be("Development");
    }
}
