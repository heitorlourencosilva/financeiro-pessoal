using System.Net;
using System.Text;
using Financeiro.Api.Components;
using FluentAssertions;
using Xunit;

namespace Financeiro.Tests.Components;

// Helper único que interpreta o corpo de erro da API (ProblemDetails do FastEndpoints e formato legado em objeto).
public class ErrosApiTests
{
    [Fact]
    public void ExtrairMensagens_ErrorsEmArray_UneTodasAsReasonsNaOrdemOriginal()
    {
        var corpo = """{"title":"Bad Request","status":400,"detail":"Primeira","errors":[{"name":"valor","reason":"O valor deve ser maior que zero."},{"name":"descricao","reason":"Informe a descrição."}]}""";

        ErrosApi.ExtrairMensagens(corpo).Should().Be("O valor deve ser maior que zero. Informe a descrição.");
    }

    [Fact]
    public void ExtrairMensagens_ErrorsEmArrayComReasonsVaziasEDuplicadas_IgnoraVaziasEDuplicatas()
    {
        var corpo = """{"errors":[{"name":"a","reason":"Erro A."},{"name":"b","reason":""},{"name":"c","reason":"  "},{"name":"d","reason":"Erro A."},{"name":"e","reason":"Erro B."}]}""";

        ErrosApi.ExtrairMensagens(corpo).Should().Be("Erro A. Erro B.");
    }

    [Fact]
    public void ExtrairMensagens_ErrorsEmObjeto_UneMensagensDosCampos()
    {
        var corpo = """{"errors":{"campo":["a","b"]}}""";

        ErrosApi.ExtrairMensagens(corpo).Should().Be("a. b.");
    }

    [Fact]
    public void ExtrairMensagens_SemErrors_UsaDetail()
    {
        var corpo = """{"title":"Bad Request","detail":"Nome duplicado"}""";

        ErrosApi.ExtrairMensagens(corpo).Should().Be("Nome duplicado.");
    }

    [Fact]
    public void ExtrairMensagens_SemErrorsESemDetail_UsaTitle()
    {
        var corpo = """{"title":"Bad Request","status":400}""";

        ErrosApi.ExtrairMensagens(corpo).Should().Be("Bad Request.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("isto não é json")]
    [InlineData("""{"status":400}""")]
    [InlineData("[]")]
    public void ExtrairMensagens_CorpoSemMensagemUtil_RetornaNulo(string corpo) =>
        ErrosApi.ExtrairMensagens(corpo).Should().BeNull();

    [Theory]
    [InlineData("""{"errors":[{"name":"a","reason":"Sem ponto"}]}""", "Sem ponto.")]
    [InlineData("""{"errors":[{"name":"a","reason":"Pergunta?"},{"name":"b","reason":"Aviso!"},{"name":"c","reason":"Fim."}]}""", "Pergunta? Aviso! Fim.")]
    [InlineData("""{"errors":{"campo":["a","b"]}}""", "a. b.")]
    [InlineData("""{"detail":"Nome duplicado"}""", "Nome duplicado.")]
    public void ExtrairMensagens_GaranteUmPontoFinalPorMensagem(string corpo, string esperado) =>
        ErrosApi.ExtrairMensagens(corpo).Should().Be(esperado);

    [Fact]
    public async Task MensagemAsync_ComMensagensNaApi_PrefixaPadraoSemPontoFinal()
    {
        using var resposta = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                """{"errors":[{"name":"arquivo","reason":"Linha 2: data inválida '31/02/2026'."}]}""",
                Encoding.UTF8, "application/json")
        };

        var mensagem = await ErrosApi.MensagemAsync(resposta, "Não foi possível importar o arquivo.");

        mensagem.Should().Be("Não foi possível importar o arquivo. Linha 2: data inválida '31/02/2026'.");
    }

    [Fact]
    public async Task MensagemAsync_PadraoSemPontoEMensagemSemPonto_AcrescentaPontoNaMensagem()
    {
        using var resposta = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                """{"errors":[{"name":"d","reason":"A descrição é obrigatória"}]}""",
                Encoding.UTF8, "application/json")
        };

        var mensagem = await ErrosApi.MensagemAsync(resposta, "Não foi possível salvar a regra");

        mensagem.Should().Be("Não foi possível salvar a regra. A descrição é obrigatória.");
    }

    [Fact]
    public async Task MensagemAsync_VariasMensagens_UneComEspaco()
    {
        using var resposta = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                """{"errors":[{"name":"a","reason":"Erro A"},{"name":"b","reason":"Erro B."}]}""",
                Encoding.UTF8, "application/json")
        };

        var mensagem = await ErrosApi.MensagemAsync(resposta, "Falhou.");

        mensagem.Should().Be("Falhou. Erro A. Erro B.");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "")]
    [InlineData(HttpStatusCode.BadRequest, "isto não é json")]
    [InlineData(HttpStatusCode.BadRequest, """{"status":400}""")]
    [InlineData(HttpStatusCode.InternalServerError, "<html>erro</html>")]
    public async Task MensagemAsync_CorpoSemMensagemUtil_UsaPadraoComCodigoHttpSemCorpoBruto(
        HttpStatusCode status, string corpo)
    {
        using var resposta = new HttpResponseMessage(status)
        {
            Content = new StringContent(corpo, Encoding.UTF8, "application/json")
        };

        var mensagem = await ErrosApi.MensagemAsync(resposta, "Não foi possível criar a transação.");

        mensagem.Should().Be($"Não foi possível criar a transação (HTTP {(int)status}).");
        mensagem.Should().NotContain("<html>").And.NotContain("isto não é json");
    }

    [Fact]
    public async Task MensagemAsync_HtmlCom500_NaoVazaCorpoBruto()
    {
        using var resposta = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("<html>erro</html>", Encoding.UTF8, "text/html")
        };

        var mensagem = await ErrosApi.MensagemAsync(resposta, "Não foi possível criar a transação.");

        mensagem.Should().Be("Não foi possível criar a transação (HTTP 500).");
    }
}
