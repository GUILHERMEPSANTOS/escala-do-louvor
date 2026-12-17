using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace EscalaDoLouvor.IntegrationTests;

/// <summary>Base dos testes de API: cliente HTTP e atalhos de JSON.</summary>
public abstract class ApiTestBase(ApiFixture fixture)
    : IClassFixture<ApiFixture>, IAsyncLifetime
{
    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    protected HttpClient Client => fixture.Client;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected static StringContent JsonBody(object payload) =>
        new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

    protected async Task<T> ReadAsync<T>(HttpResponseMessage resposta)
    {
        var valor = await resposta.Content.ReadFromJsonAsync<T>(JsonOptions);
        Assert.NotNull(valor);
        return valor;
    }

    protected async Task<JsonElement> ReadJsonAsync(HttpResponseMessage resposta)
    {
        var texto = await resposta.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(texto);
        return document.RootElement.Clone();
    }

    protected async Task<JsonElement> GenerateQuarterAsync(string palavraDoLider)
    {
        var resposta = await Client.PostAsync(
            "/api/generate",
            JsonBody(new { modo = "quarter", data = "2026-12-20", palavraDoLider }));
        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
        var data = await ReadJsonAsync(resposta);
        return data.GetProperty("escalas");
    }
}
