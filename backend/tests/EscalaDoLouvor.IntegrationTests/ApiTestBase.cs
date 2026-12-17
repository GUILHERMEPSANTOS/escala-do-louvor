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

    protected async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        Assert.NotNull(value);
        return value;
    }

    protected async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    protected async Task<JsonElement> GenerateQuarterAsync(string palavraDoLider)
    {
        var response = await Client.PostAsync(
            "/api/generate",
            JsonBody(new { mode = "quarter", date = "2026-12-20", palavraDoLider }));
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var data = await ReadJsonAsync(response);
        return data.GetProperty("escalas");
    }
}
