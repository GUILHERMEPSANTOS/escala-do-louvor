using EscalaDoLouvor.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace EscalaDoLouvor.IntegrationTests;

/// <summary>
/// Sobe a API de verdade (WebApplicationFactory) contra um PostgreSQL de
/// verdade. O banco vem de Testcontainers (postgres:17) quando há Docker;
/// sem Docker, usa a variável ESCALA_TEST_CONNECTION (connection string
/// administrativa para o banco "postgres") e cria um banco temporário.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string? _adminConnectionString;
    private string? _databaseName;

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await ResolveConnectionStringAsync();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", connectionString);
        });
        Client = Factory.CreateClient();
    }

    /// <summary>Limpa todas as tabelas e reaplica o seed (estado inicial de cada teste).</summary>
    public async Task ResetAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE volunteer_responses, sunday_plan_assignments, "
            + "musician_unavailabilities, sunday_plans, musicians, hymns "
            + "RESTART IDENTITY CASCADE");
        await DatabaseSeeder.SeedAsync(dbContext, CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
        else if (_adminConnectionString is not null && _databaseName is not null)
        {
            await using var connection = new NpgsqlConnection(_adminConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private async Task<string> ResolveConnectionStringAsync()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("ESCALA_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            _adminConnectionString = fromEnvironment;
            _databaseName = $"escala_test_{Guid.NewGuid():N}"[..24];

            await using var connection = new NpgsqlConnection(fromEnvironment);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"CREATE DATABASE \"{_databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();

            var builder = new NpgsqlConnectionStringBuilder(fromEnvironment)
            {
                Database = _databaseName,
            };
            return builder.ConnectionString;
        }

        _container = new PostgreSqlBuilder("postgres:17")
            .WithDatabase("escala_louvor_test")
            .WithUsername("escala")
            .WithPassword("escala_test")
            .Build();
        await _container.StartAsync();
        return _container.GetConnectionString();
    }
}
