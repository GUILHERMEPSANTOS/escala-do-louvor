using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.Application.Abstractions;

/// <summary>
/// Portas de persistência dos casos de uso. Existem para a camada de
/// aplicação não depender do EF Core: cada repositório expõe só as
/// consultas que os casos de uso realmente fazem, sempre ordenadas de
/// forma determinística (ids e datas), porque o algoritmo de escala
/// depende dessa ordem nos desempates.
/// </summary>
public interface IHymnRepository
{
    Task<IReadOnlyList<Hymn>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Hymn>> GetAllReadOnlyAsync(CancellationToken cancellationToken);

    Task<Hymn?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    void Add(Hymn hymn);

    void Remove(Hymn hymn);
}

public interface IMusicianRepository
{
    /// <summary>Músicos com suas indisponibilidades, ordenados por id.</summary>
    Task<IReadOnlyList<Musician>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Musician>> GetAllReadOnlyAsync(CancellationToken cancellationToken);

    Task<Musician?> GetByIdAsync(int id, CancellationToken cancellationToken);

    void Add(Musician musician);

    void Remove(Musician musician);
}

public interface IPlanRepository
{
    /// <summary>Escalas com suas atribuições, ordenadas por data.</summary>
    Task<IReadOnlyList<SundayPlan>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SundayPlan>> GetAllReadOnlyAsync(CancellationToken cancellationToken);

    Task<SundayPlan?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken);

    Task<bool> AnyPlanUsesHymnAsync(int hymnId, CancellationToken cancellationToken);

    void Add(SundayPlan plan);

    void Remove(SundayPlan plan);
}

public interface IVolunteerResponseRepository
{
    Task<IReadOnlyList<VolunteerResponse>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken);

    /// <summary>Registra a resposta substituindo a anterior do mesmo trio (data, músico, função).</summary>
    Task ReplaceAsync(VolunteerResponse response, CancellationToken cancellationToken);
}

/// <summary>Confirma as mudanças e delimita transações dos casos de uso.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task ExecuteInTransactionAsync(
        Func<Task> operation,
        CancellationToken cancellationToken);
}

/// <summary>Gera o arquivo .xlsx a partir das linhas montadas pelo domínio.</summary>
public interface IExcelExporter
{
    byte[] Export(
        IReadOnlyList<IReadOnlyList<string>> escalaRows,
        IReadOnlyList<IReadOnlyList<string>> repertorioRows,
        IReadOnlyList<IReadOnlyList<string>> equipeRows);
}
