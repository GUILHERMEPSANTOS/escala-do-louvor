using System.Net;
using System.Text.Json;

namespace EscalaDoLouvor.IntegrationTests;

/// <summary>
/// Porte dos testes de <c>tests/api/api.test.ts</c> (geração, preservação
/// de confirmados, respostas/assistente e exportação), agora contra HTTP
/// e PostgreSQL de verdade.
/// </summary>
public sealed class GenerateApiTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task EstadoInicial_Traz3HinosE12MusicosECantores()
    {
        var resposta = await Client.GetAsync("/api/state", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var state = await ReadJsonAsync(resposta);
        Assert.Equal(3, state.GetProperty("hinos").GetArrayLength());
        Assert.Equal(12, state.GetProperty("musicos").GetArrayLength());
        Assert.Equal(0, state.GetProperty("escalas").GetArrayLength());
    }

    [Fact]
    public async Task TrimestreComPoder_Gera20DeDezembroComNaUncaoDeDeusEVemCantarLouvores()
    {
        var escalas = await GenerateQuarterAsync("Poder");
        Assert.Equal(13, escalas.GetArrayLength());
        Assert.Equal("2026-12-20", escalas[0].GetProperty("data").GetString());
        Assert.Equal(
            [3, 2],
            escalas[0].GetProperty("hinosIds").EnumerateArray()
                .Select(id => id.GetInt32()).ToArray());
    }

    [Fact]
    public async Task ModoInvalido_RetornaErro400Estruturado()
    {
        var resposta = await Client.PostAsync("/api/generate", JsonBody(new { modo = "ano", palavraDoLider = string.Empty }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await ReadJsonAsync(resposta);
        Assert.Contains("modo", problema.GetProperty("message").GetString());
        Assert.Equal(400, problema.GetProperty("status").GetInt32());
        Assert.Equal(
            "application/problema+json",
            resposta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task RemontarOTrimestre_PreservaODomingoConfirmado()
    {
        await GenerateQuarterAsync("Poder");

        var confirmResponse = await Client.PatchAsync("/api/escalas/2026-12-20", JsonBody(new { status = "confirmed" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);

        var escalas = await GenerateQuarterAsync("Unção");
        Assert.Equal("confirmed", escalas[0].GetProperty("status").GetString());
        Assert.Equal("Poder", escalas[0].GetProperty("palavraDoLider").GetString());
        Assert.Equal("Unção", escalas[1].GetProperty("palavraDoLider").GetString());
    }

    [Fact]
    public async Task NaoPosso_SugereSubstitutoDaMesmaFuncao()
    {
        var escalas = await GenerateQuarterAsync("Unção");
        var tecladoId = escalas[0].GetProperty("alocacoes")
            .GetProperty("Teclado").GetInt32();

        var resposta = await Client.PostAsync("/api/respostas", JsonBody(new
        {
            data = "2026-12-20",
            musicoId = tecladoId,
            instrumento = "Teclado",
            status = "cannot",
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var data = await ReadJsonAsync(resposta);
        var sugestao = data.GetProperty("sugestao");
        Assert.NotEqual(JsonValueKind.Null, sugestao.ValueKind);
        Assert.NotEqual(string.Empty, sugestao.GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Assistente_ListaProblemasEExplicaODomingo()
    {
        await GenerateQuarterAsync("Unção");

        var problemsResponse = await Client.PostAsync("/api/assistant", JsonBody(new { tipo = "problemas" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, problemsResponse.StatusCode);
        var problemas = await ReadJsonAsync(problemsResponse);
        Assert.Equal(
            JsonValueKind.Array, problemas.GetProperty("problemas").ValueKind);

        var explainResponse = await Client.PostAsync("/api/assistant", JsonBody(new { tipo = "explain", data = "2026-12-20" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, explainResponse.StatusCode);
        var explain = await ReadJsonAsync(explainResponse);
        var linhas = explain.GetProperty("linhas");
        Assert.True(linhas.GetArrayLength() > 0);
        Assert.Contains(
            "Na unção de Deus",
            string.Join(" ", linhas.EnumerateArray().Select(linha => linha.GetString())));
    }

    [Fact]
    public async Task Exporta_XlsxValidoComAsAbasEscalaRepertorioEEquipe()
    {
        await GenerateQuarterAsync("Poder");

        var resposta = await Client.PostAsync("/api/export", JsonBody(new { datas = Array.Empty<string>() }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(
            "spreadsheetml", resposta.Content.Headers.ContentType?.MediaType);

        var bytes = await resposta.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        // Arquivos .xlsx são zips: começam com a assinatura "PK".
        Assert.Equal("PK", System.Text.Encoding.UTF8.GetString(bytes[..2]));

        using var workbook = new ClosedXML.Excel.XLWorkbook(new MemoryStream(bytes));
        Assert.Equal(
            ["Escala", "Repertório", "Equipe"],
            workbook.Worksheets.Select(sheet => sheet.Name).ToArray());

        var escala = workbook.Worksheet("Escala");
        Assert.Equal("2026-12-20", escala.Cell(2, 1).GetString());
        Assert.Contains("Na unção de Deus", escala.Cell(2, 4).GetString());
        Assert.Contains("Vem cantar louvores", escala.Cell(2, 5).GetString());
    }
}
