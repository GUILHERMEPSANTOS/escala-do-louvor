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
        var response = await Client.GetAsync("/api/state", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var state = await ReadJsonAsync(response);
        Assert.Equal(3, state.GetProperty("hymns").GetArrayLength());
        Assert.Equal(12, state.GetProperty("musicians").GetArrayLength());
        Assert.Equal(0, state.GetProperty("plans").GetArrayLength());
    }

    [Fact]
    public async Task TrimestreComPoder_Gera20DeDezembroComNaUncaoDeDeusEVemCantarLouvores()
    {
        var plans = await GenerateQuarterAsync("Poder");
        Assert.Equal(13, plans.GetArrayLength());
        Assert.Equal("2026-12-20", plans[0].GetProperty("date").GetString());
        Assert.Equal(
            [3, 2],
            plans[0].GetProperty("hymnIds").EnumerateArray()
                .Select(id => id.GetInt32()).ToArray());
    }

    [Fact]
    public async Task ModoInvalido_RetornaErro400Estruturado()
    {
        var response = await Client.PostAsync("/api/generate", JsonBody(new { mode = "ano", leaderWords = string.Empty }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await ReadJsonAsync(response);
        Assert.Contains("mode", problem.GetProperty("message").GetString());
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task RemontarOTrimestre_PreservaODomingoConfirmado()
    {
        await GenerateQuarterAsync("Poder");

        var confirmResponse = await Client.PatchAsync("/api/plans/2026-12-20", JsonBody(new { status = "confirmed" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);

        var plans = await GenerateQuarterAsync("Unção");
        Assert.Equal("confirmed", plans[0].GetProperty("status").GetString());
        Assert.Equal("Poder", plans[0].GetProperty("leaderWords").GetString());
        Assert.Equal("Unção", plans[1].GetProperty("leaderWords").GetString());
    }

    [Fact]
    public async Task NaoPosso_SugereSubstitutoDaMesmaFuncao()
    {
        var plans = await GenerateQuarterAsync("Unção");
        var tecladoId = plans[0].GetProperty("assignments")
            .GetProperty("Teclado").GetInt32();

        var response = await Client.PostAsync("/api/responses", JsonBody(new
        {
            date = "2026-12-20",
            musicianId = tecladoId,
            instrument = "Teclado",
            status = "cannot",
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = await ReadJsonAsync(response);
        var suggestion = data.GetProperty("suggestion");
        Assert.NotEqual(JsonValueKind.Null, suggestion.ValueKind);
        Assert.NotEqual(string.Empty, suggestion.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Assistente_ListaProblemasEExplicaODomingo()
    {
        await GenerateQuarterAsync("Unção");

        var problemsResponse = await Client.PostAsync("/api/assistant", JsonBody(new { kind = "problems" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, problemsResponse.StatusCode);
        var problems = await ReadJsonAsync(problemsResponse);
        Assert.Equal(
            JsonValueKind.Array, problems.GetProperty("problems").ValueKind);

        var explainResponse = await Client.PostAsync("/api/assistant", JsonBody(new { kind = "explain", date = "2026-12-20" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, explainResponse.StatusCode);
        var explain = await ReadJsonAsync(explainResponse);
        var lines = explain.GetProperty("lines");
        Assert.True(lines.GetArrayLength() > 0);
        Assert.Contains(
            "Na unção de Deus",
            string.Join(" ", lines.EnumerateArray().Select(line => line.GetString())));
    }

    [Fact]
    public async Task Exporta_XlsxValidoComAsAbasEscalaRepertorioEEquipe()
    {
        await GenerateQuarterAsync("Poder");

        var response = await Client.PostAsync("/api/export", JsonBody(new { dates = Array.Empty<string>() }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "spreadsheetml", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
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
