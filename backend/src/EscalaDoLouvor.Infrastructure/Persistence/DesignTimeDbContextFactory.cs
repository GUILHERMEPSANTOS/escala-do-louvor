using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EscalaDoLouvor.Infrastructure.Persistence;

/// <summary>
/// Fábrica usada pelas ferramentas do EF Core (migrations) em tempo de
/// design. A connection string vem de ESCALA_CONNECTION_STRING ou cai no
/// padrão local de desenvolvimento.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ESCALA_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=escala_louvor;Username=escala;Password=escala_dev";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;
        return new AppDbContext(options);
    }
}
