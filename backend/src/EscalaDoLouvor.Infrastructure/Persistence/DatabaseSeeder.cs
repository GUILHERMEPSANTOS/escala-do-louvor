using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;

namespace EscalaDoLouvor.Infrastructure.Persistence;

/// <summary>
/// Seed idempotente dos dados reais (3 hinos e 12 músicos/cantores):
/// só insere quando a tabela está vazia, então pode rodar a cada subida
/// da API sem duplicar nada.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var seededHymns = false;
        if (!await dbContext.Hymns.AnyAsync(cancellationToken))
        {
            dbContext.Hymns.AddRange(SeedData.Hymns());
            seededHymns = true;
        }

        var seededMusicians = false;
        if (!await dbContext.Musicians.AnyAsync(cancellationToken))
        {
            dbContext.Musicians.AddRange(SeedData.Musicians());
            seededMusicians = true;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Os ids do seed são explícitos (1..3 e 1..12); sem avançar as
        // sequences de identidade, o próximo cadastro colidiria com eles.
        if (seededHymns)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT setval(pg_get_serial_sequence('hymns', 'id'), "
                + "(SELECT MAX(id) FROM hymns))",
                cancellationToken);
        }

        if (seededMusicians)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT setval(pg_get_serial_sequence('musicians', 'id'), "
                + "(SELECT MAX(id) FROM musicians))",
                cancellationToken);
        }
    }
}
