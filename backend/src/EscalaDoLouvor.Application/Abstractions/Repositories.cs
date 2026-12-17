using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.Application.Abstractions;

/// <summary>
/// Portas de persistência dos casos de uso. Existem para a camada de
/// aplicação não depender do EF Core: cada repositório expõe só as
/// consultas que os casos de uso realmente fazem, sempre ordenadas de
/// forma determinística (ids e datas), porque o algoritmo de escala
/// depende dessa ordem nos desempates.
/// </summary>
public interface IHinoRepository
{
    Task<IReadOnlyList<Hino>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Hino>> GetAllReadOnlyAsync(CancellationToken cancellationToken);

    Task<Hino?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    void Add(Hino hino);

    void Remove(Hino hino);
}

public interface IMusicoRepository
{
    /// <summary>Músicos com suas indisponibilidades, ordenados por id.</summary>
    Task<IReadOnlyList<Musico>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Musico>> GetAllReadOnlyAsync(CancellationToken cancellationToken);

    Task<Musico?> GetByIdAsync(int id, CancellationToken cancellationToken);

    void Add(Musico musico);

    void Remove(Musico musico);
}

public interface IEscalaRepository
{
    /// <summary>Escalas com suas atribuições, ordenadas por data.</summary>
    Task<IReadOnlyList<EscalaDomingo>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<EscalaDomingo>> GetAllReadOnlyAsync(CancellationToken cancellationToken);

    Task<EscalaDomingo?> GetByDateAsync(DateOnly data, CancellationToken cancellationToken);

    Task<bool> AnyPlanUsesHymnAsync(int hinoId, CancellationToken cancellationToken);

    void Add(EscalaDomingo escala);

    void Remove(EscalaDomingo escala);
}

public interface IRespostaVoluntarioRepository
{
    Task<IReadOnlyList<RespostaVoluntario>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken);

    /// <summary>Registra a resposta substituindo a anterior do mesmo trio (data, músico, função).</summary>
    Task ReplaceAsync(RespostaVoluntario resposta, CancellationToken cancellationToken);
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
