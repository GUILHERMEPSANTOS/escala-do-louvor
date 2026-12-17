using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;

namespace EscalaDoLouvor.Infrastructure.Persistence;

/// <summary>Contexto do EF Core sobre o PostgreSQL.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<Hymn> Hymns => Set<Hymn>();

    public DbSet<Musician> Musicians => Set<Musician>();

    public DbSet<SundayPlan> Plans => Set<SundayPlan>();

    public DbSet<VolunteerResponse> Responses => Set<VolunteerResponse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
