using System.Text.Json;

namespace Financeiro.Api.Components;

// Interpreta o corpo de erro da API (ProblemDetails do FastEndpoints e formato legado em objeto).
public static class ErrosApi
{
    public static string? ExtrairMensagens(string corpo)
    {
        if (string.IsNullOrWhiteSpace(corpo))
            return null;

        try
        {
            using var documento = JsonDocument.Parse(corpo);
            var raiz = documento.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object)
                return null;

            if (raiz.TryGetProperty("errors", out var erros))
            {
                var mensagens = ExtrairDeErrors(erros);
                if (mensagens is not null)
                    return mensagens;
            }

            var texto = LerTexto(raiz, "detail") ?? LerTexto(raiz, "title");
            return texto is null ? null : ComPontoFinal(texto);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static async Task<string> MensagemAsync(HttpResponseMessage resposta, string padrao)
    {
        var corpo = await resposta.Content.ReadAsStringAsync();
        var mensagens = ExtrairMensagens(corpo);
        var inicio = padrao.TrimEnd().TrimEnd('.');
        return mensagens is null
            ? $"{inicio} (HTTP {(int)resposta.StatusCode})."
            : $"{inicio}. {mensagens}";
    }

    private static string? ExtrairDeErrors(JsonElement erros)
    {
        IEnumerable<string?> mensagens = erros.ValueKind switch
        {
            JsonValueKind.Array => erros.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.Object)
                .Select(e => LerTexto(e, "reason")),
            JsonValueKind.Object => erros.EnumerateObject()
                .Where(p => p.Value.ValueKind == JsonValueKind.Array)
                .SelectMany(p => p.Value.EnumerateArray())
                .Where(v => v.ValueKind == JsonValueKind.String)
                .Select(v => v.GetString()),
            _ => []
        };

        var unidas = string.Join(" ", mensagens
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Select(m => ComPontoFinal(m!))
            .Distinct());
        return unidas.Length == 0 ? null : unidas;
    }

    private static string ComPontoFinal(string mensagem)
    {
        var texto = mensagem.Trim();
        return texto.EndsWith('.') || texto.EndsWith('!') || texto.EndsWith('?') ? texto : texto + ".";
    }

    private static string? LerTexto(JsonElement objeto, string nome)
    {
        if (!objeto.TryGetProperty(nome, out var valor) || valor.ValueKind != JsonValueKind.String)
            return null;

        var texto = valor.GetString();
        return string.IsNullOrWhiteSpace(texto) ? null : texto;
    }
}
