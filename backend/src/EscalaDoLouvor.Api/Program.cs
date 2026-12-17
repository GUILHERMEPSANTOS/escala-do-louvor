using System.Text.Json;
using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application;
using EscalaDoLouvor.Infrastructure;
using EscalaDoLouvor.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Connection string \"Default\" não configurada. Defina ConnectionStrings__Default ou ajuste appsettings.json.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        // As chaves de dicionário são nomes de função ("Violão", "Teclado")
        // e ids: precisam sair exatamente como estão.
        options.JsonSerializerOptions.DictionaryKeyPolicy = null;
    });

// Falhas de leitura do corpo (JSON inválido, tipos incompatíveis) usam a
// mesma estratégia ProblemDetails das demais respostas de erro.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = contexto =>
    {
        var problema = ProblemDetailsFactory.InvalidBody(contexto.HttpContext);
        return new ObjectResult(problema)
        {
            StatusCode = problema.Status,
            ContentTypes = { "application/problem+json" },
        };
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(swagger =>
{
    swagger.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Escala do Louvor — API",
        Version = "v1",
        Description =
            "API de escalas de hinos de domingo da igreja: geração de escalas, "
            + "repertório, equipe, respostas dos voluntários, assistente e exportação em Excel.",
    });
});

builder.Services.AddCors(cors => cors.AddPolicy("Frontend", policy => policy
    .WithOrigins("http://localhost:3000")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors("Frontend");
app.UseSwagger();
app.UseSwaggerUI(swagger =>
{
    swagger.SwaggerEndpoint("/swagger/v1/swagger.json", "Escala do Louvor v1");
    swagger.RoutePrefix = "swagger";
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

await MigrateAndSeedAsync(app);

app.Run();

static async Task MigrateAndSeedAsync(WebApplication app)
{
    // Aplica migrations e o seed idempotente na subida. A pequena espera
    // cobre o intervalo em que o PostgreSQL do compose ainda está subindo.
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.MigrateAsync();
            await DatabaseSeeder.SeedAsync(dbContext, CancellationToken.None);
            return;
        }
        catch (Exception exception) when (attempt < 10)
        {
            app.Logger.LogWarning(
                exception,
                "Banco de dados ainda não respondeu (tentativa {Attempt}); tentando de novo",
                attempt);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}

public partial class Program;
