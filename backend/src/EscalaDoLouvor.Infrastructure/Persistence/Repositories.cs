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
public sealed class HinoRepository(AppDbContext dbContext) : IHinoRepository
{
    public async Task<IReadOnlyList<Hino>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Hinos.OrderBy(hino => hino.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Hino>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Hinos.AsNoTracking().OrderBy(hino => hino.Id)
            .ToListAsync(cancellationToken);

    public Task<Hino?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Hinos.FirstOrDefaultAsync(hino => hino.Id == id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        dbContext.Hinos.CountAsync(cancellationToken);

    public void Add(Hino hino) => dbContext.Hinos.Add(hino);

    public void Remove(Hino hino) => dbContext.Hinos.Remove(hino);
}

public sealed class MusicoRepository(AppDbContext dbContext) : IMusicoRepository
{
    public async Task<IReadOnlyList<Musico>> GetAllAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Musicos
            .Include(musico => musico.Indisponibilidades)
            .OrderBy(musico => musico.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Musico>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Musicos
            .AsNoTracking()
            .Include(musico => musico.Indisponibilidades)
            .OrderBy(musico => musico.Id)
            .ToListAsync(cancellationToken);

    public Task<Musico?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Musicos
            .Include(musico => musico.Indisponibilidades)
            .FirstOrDefaultAsync(musico => musico.Id == id, cancellationToken);

    public void Add(Musico musico) => dbContext.Musicos.Add(musico);

    public void Remove(Musico musico) => dbContext.Musicos.Remove(musico);
}

public sealed class EscalaRepository(AppDbContext dbContext) : IEscalaRepository
{
    public async Task<IReadOnlyList<EscalaDomingo>> GetAllAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Escalas
            .Include(escala => escala.Alocacoes)
            .OrderBy(escala => escala.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<EscalaDomingo>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Escalas
            .AsNoTracking()
            .Include(escala => escala.Alocacoes)
            .OrderBy(escala => escala.Date)
            .ToListAsync(cancellationToken);

    public Task<EscalaDomingo?> GetByDateAsync(
        DateOnly data,
        CancellationToken cancellationToken) =>
        dbContext.Escalas
            .Include(escala => escala.Alocacoes)
            .FirstOrDefaultAsync(escala => escala.Date == data, cancellationToken);

    public Task<bool> AnyPlanUsesHymnAsync(int hinoId, CancellationToken cancellationToken) =>
        dbContext.Escalas.AnyAsync(
            escala => escala.PrimeiroHinoId == hinoId || escala.SegundoHinoId == hinoId,
            cancellationToken);

    public void Add(EscalaDomingo escala) => dbContext.Escalas.Add(escala);

    public void Remove(EscalaDomingo escala) => dbContext.Escalas.Remove(escala);
}

public sealed class RespostaVoluntarioRepository(AppDbContext dbContext)
    : IRespostaVoluntarioRepository
{
    public async Task<IReadOnlyList<RespostaVoluntario>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Respostas.AsNoTracking().OrderBy(resposta => resposta.Id)
            .ToListAsync(cancellationToken);

    public async Task ReplaceAsync(
        RespostaVoluntario resposta,
        CancellationToken cancellationToken)
    {
        var existente = await dbContext.Respostas.FirstOrDefaultAsync(
            item => item.Date == resposta.Date
                && item.MusicoId == resposta.MusicoId
                && item.Instrumento == resposta.Instrumento,
            cancellationToken);
        if (existente is not null)
        {
            dbContext.Respostas.Remove(existente);
        }

        dbContext.Respostas.Add(resposta);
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
