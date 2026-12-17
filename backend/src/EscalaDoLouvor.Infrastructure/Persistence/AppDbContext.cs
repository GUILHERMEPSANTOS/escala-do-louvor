using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;

namespace EscalaDoLouvor.Infrastructure.Persistence;

/// <summary>Contexto do EF Core sobre o PostgreSQL.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<Hino> Hinos => Set<Hino>();

    public DbSet<Musico> Musicos => Set<Musico>();

    public DbSet<EscalaDomingo> Escalas => Set<EscalaDomingo>();

    public DbSet<RespostaVoluntario> Respostas => Set<RespostaVoluntario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
