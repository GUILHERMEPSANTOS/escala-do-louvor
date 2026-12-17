using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;

namespace EscalaDoLouvor.Infrastructure.Persistence;

/// <summary>
/// Repositórios EF Core. As leituras são sempre ordenadas (ids e datas)
/// porque o algoritmo de escala depende dessa ordem nos desempates;
/// leituras somente-leitura usam AsNoTracking para não materializar
/// estado desnecessário.
/// </summary>
public sealed class HymnRepository(AppDbContext dbContext) : IHymnRepository
{
    public async Task<IReadOnlyList<Hymn>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Hymns.OrderBy(hymn => hymn.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Hymn>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Hymns.AsNoTracking().OrderBy(hymn => hymn.Id)
            .ToListAsync(cancellationToken);

    public Task<Hymn?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Hymns.FirstOrDefaultAsync(hymn => hymn.Id == id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        dbContext.Hymns.CountAsync(cancellationToken);

    public void Add(Hymn hymn) => dbContext.Hymns.Add(hymn);

    public void Remove(Hymn hymn) => dbContext.Hymns.Remove(hymn);
}

public sealed class MusicianRepository(AppDbContext dbContext) : IMusicianRepository
{
    public async Task<IReadOnlyList<Musician>> GetAllAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Musicians
            .Include(musician => musician.Unavailabilities)
            .OrderBy(musician => musician.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Musician>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Musicians
            .AsNoTracking()
            .Include(musician => musician.Unavailabilities)
            .OrderBy(musician => musician.Id)
            .ToListAsync(cancellationToken);

    public Task<Musician?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Musicians
            .Include(musician => musician.Unavailabilities)
            .FirstOrDefaultAsync(musician => musician.Id == id, cancellationToken);

    public void Add(Musician musician) => dbContext.Musicians.Add(musician);

    public void Remove(Musician musician) => dbContext.Musicians.Remove(musician);
}

public sealed class PlanRepository(AppDbContext dbContext) : IPlanRepository
{
    public async Task<IReadOnlyList<SundayPlan>> GetAllAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Plans
            .Include(plan => plan.Assignments)
            .OrderBy(plan => plan.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SundayPlan>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Plans
            .AsNoTracking()
            .Include(plan => plan.Assignments)
            .OrderBy(plan => plan.Date)
            .ToListAsync(cancellationToken);

    public Task<SundayPlan?> GetByDateAsync(
        DateOnly date,
        CancellationToken cancellationToken) =>
        dbContext.Plans
            .Include(plan => plan.Assignments)
            .FirstOrDefaultAsync(plan => plan.Date == date, cancellationToken);

    public Task<bool> AnyPlanUsesHymnAsync(int hymnId, CancellationToken cancellationToken) =>
        dbContext.Plans.AnyAsync(
            plan => plan.FirstHymnId == hymnId || plan.SecondHymnId == hymnId,
            cancellationToken);

    public void Add(SundayPlan plan) => dbContext.Plans.Add(plan);

    public void Remove(SundayPlan plan) => dbContext.Plans.Remove(plan);
}

public sealed class VolunteerResponseRepository(AppDbContext dbContext)
    : IVolunteerResponseRepository
{
    public async Task<IReadOnlyList<VolunteerResponse>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Responses.AsNoTracking().OrderBy(response => response.Id)
            .ToListAsync(cancellationToken);

    public async Task ReplaceAsync(
        VolunteerResponse response,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Responses.FirstOrDefaultAsync(
            item => item.Date == response.Date
                && item.MusicianId == response.MusicianId
                && item.Instrument == response.Instrument,
            cancellationToken);
        if (existing is not null)
        {
            dbContext.Responses.Remove(existing);
        }

        dbContext.Responses.Add(response);
    }
}

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(
        Func<Task> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await operation();
        await transaction.CommitAsync(cancellationToken);
    }
}
