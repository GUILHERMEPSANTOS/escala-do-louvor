using System.Net;
using System.Text.Json;

namespace EscalaDoLouvor.IntegrationTests;

/// <summary>
/// Cobertura adicional de integração: CRUD de hinos/músicos, conflitos,
/// indisponibilidades, substituto aplicado, assistente (ask/whatsapp),
/// ProblemDetails e corpo inválido.
/// </summary>
public sealed class CrudApiTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Hymns_CriaEditaERemove()
    {
        var createResponse = await Client.PostAsync("/api/hinos", JsonBody(new
        {
            title = "Grandes coisas",
            tomMusical = "D",
            tomReferencia = "E",
            letra = string.Empty,
            palavrasChave = new[] { "grandes", "coisas" },
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await ReadJsonAsync(createResponse);
        var id = created.GetProperty("id").GetInt32();
        Assert.Equal("Grandes coisas", created.GetProperty("title").GetString());
        Assert.Equal(0, created.GetProperty("timesUsed").GetInt32());

        var updateResponse = await Client.PutAsync($"/api/hinos/{id}", JsonBody(new
        {
            title = "Grandes coisas",
            tomMusical = "C",
            tomReferencia = "E",
            letra = string.Empty,
            palavrasChave = new[] { "grandes" },
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadJsonAsync(updateResponse);
        Assert.Equal("C", updated.GetProperty("tomMusical").GetString());

        var deleteResponse = await Client.DeleteAsync($"/api/hinos/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deleted = await ReadJsonAsync(deleteResponse);
        Assert.True(deleted.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task Hymns_ExcluirHinoEmUsoRetorna409ComMensagemOriginal()
    {
        await GenerateQuarterAsync("Poder");

        var response = await Client.DeleteAsync("/api/hinos/3", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problema = await ReadJsonAsync(response);
        Assert.Equal(
            "Este hino já está em alguma escala. Ajuste as escalas antes de removê-lo.",
            problema.GetProperty("message").GetString());
        Assert.Equal("hino.in_use", problema.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Hymns_EditarInexistenteRetorna404()
    {
        var response = await Client.PutAsync("/api/hinos/999", JsonBody(new
        {
            title = "Nada",
            tomMusical = string.Empty,
            tomReferencia = string.Empty,
            letra = string.Empty,
            palavrasChave = Array.Empty<string>(),
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problema = await ReadJsonAsync(response);
        Assert.Equal("Hino não encontrado.", problema.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Musicians_CriaComFuncaoInvalidaRetorna400()
    {
        var response = await Client.PostAsync("/api/musicos", JsonBody(new
        {
            name = "Flautista",
            instruments = new[] { "Flauta" },
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await ReadJsonAsync(response);
        Assert.Equal(
            "Função inválida: \"Flauta\".", problema.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Musicians_ExcluirRemoveDasEscalas()
    {
        await GenerateQuarterAsync("Poder");

        var response = await Client.DeleteAsync("/api/musicos/1", TestContext.Current.CancellationToken); // Cora (Violão)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var stateResponse = await Client.GetAsync("/api/state", TestContext.Current.CancellationToken);
        var state = await ReadJsonAsync(stateResponse);
        Assert.Equal(11, state.GetProperty("musicos").GetArrayLength());
        foreach (var plan in state.GetProperty("escalas").EnumerateArray())
        {
            Assert.False(
                plan.GetProperty("alocacoes").TryGetProperty("Violão", out _));
        }
    }

    [Fact]
    public async Task Unavailable_DefineDatasEDevolveEstado()
    {
        var response = await Client.PutAsync("/api/indisponiveis", JsonBody(new
        {
            musicoId = 2,
            dates = new[] { "2026-12-27", "2026-12-20", "2026-12-20" },
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var state = await ReadJsonAsync(response);
        var dates = state.GetProperty("indisponiveis").GetProperty("2");
        Assert.Equal(
            ["2026-12-20", "2026-12-27"],
            dates.EnumerateArray().Select(date => date.GetString()).ToArray());
    }

    [Fact]
    public async Task Substitute_AplicaATrocaSugerida()
    {
        var escalas = await GenerateQuarterAsync("Unção");
        var tecladoId = escalas[0].GetProperty("alocacoes")
            .GetProperty("Teclado").GetInt32();

        var responseResult = await Client.PostAsync("/api/respostas", JsonBody(new
        {
            date = "2026-12-20",
            musicoId = tecladoId,
            instrumento = "Teclado",
            status = "cannot",
        }), TestContext.Current.CancellationToken);
        var sugestao = (await ReadJsonAsync(responseResult))
            .GetProperty("sugestao");
        var substituteId = sugestao.GetProperty("id").GetInt32();

        var substituteResponse = await Client.PostAsync("/api/substitute", JsonBody(new
        {
            date = "2026-12-20",
            instrumento = "Teclado",
            musicoId = substituteId,
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, substituteResponse.StatusCode);
        var plan = await ReadJsonAsync(substituteResponse);
        Assert.Equal(
            substituteId,
            plan.GetProperty("alocacoes").GetProperty("Teclado").GetInt32());
    }

    [Fact]
    public async Task Plans_PatchComMesmaPessoaEmDuasFuncoesRetorna400()
    {
        await GenerateQuarterAsync("Poder");

        var response = await Client.PatchAsync("/api/escalas/2026-12-20", JsonBody(new
        {
            alocacoes = new Dictionary<string, int>
            {
                ["Bateria"] = 8,
                ["Guitarra"] = 8,
            },
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await ReadJsonAsync(response);
        Assert.Equal(
            "A mesma pessoa não pode ocupar duas funções no mesmo domingo.",
            problema.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Assistant_AskEWhatsAppRespondem()
    {
        await GenerateQuarterAsync("Poder");

        var askResponse = await Client.PostAsync("/api/assistant", JsonBody(new { kind = "ask", pergunta = "Quem está sobrecarregado?" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, askResponse.StatusCode);
        var ask = await ReadJsonAsync(askResponse);
        Assert.Contains("domingo(s)", ask.GetProperty("answer").GetString());

        var whatsAppResponse = await Client.PostAsync("/api/assistant", JsonBody(new { kind = "whatsapp", date = "2026-12-20" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, whatsAppResponse.StatusCode);
        var whatsApp = await ReadJsonAsync(whatsAppResponse);
        Assert.Contains(
            "Na unção de Deus — tom F", whatsApp.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Assistant_KindInvalidoRetorna400ComMensagemOriginal()
    {
        var response = await Client.PostAsync("/api/assistant", JsonBody(new { kind = "danca" }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await ReadJsonAsync(response);
        Assert.Equal(
            "O campo \"kind\" deve ser \"problemas\", \"explain\", \"ask\" ou \"whatsapp\".",
            problema.GetProperty("message").GetString());
    }

    [Fact]
    public async Task CorpoJsonInvalido_RetornaProblemDetails400()
    {
        var response = await Client.PostAsync("/api/generate", new StringContent("{invalido", System.Text.Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await ReadJsonAsync(response);
        Assert.Equal(
            "O corpo da requisição deve ser JSON válido.",
            problema.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Generate_PorMesNaoCriaDomingoPassado()
    {
        var response = await Client.PostAsync("/api/generate", JsonBody(new
        {
            mode = "month",
            year = 2026,
            month = 12,
            palavraDoLider = "Poder",
        }), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var escalas = (await ReadJsonAsync(response)).GetProperty("escalas");
        Assert.True(escalas.GetArrayLength() >= 1);
        var today = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
        foreach (var plan in escalas.EnumerateArray())
        {
            Assert.True(
                string.CompareOrdinal(plan.GetProperty("date").GetString(), today) >= 0);
        }
    }
}
