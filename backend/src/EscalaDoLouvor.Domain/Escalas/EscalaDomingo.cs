using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>Status de um domingo da escala.</summary>
public enum StatusEscala
{
    Draft,
    Confirmed,
}

/// <summary>
/// Domingo da escala: exatamente 2 hinos, equipe por função e palavra do
/// líder. Invariantes garantidas pela entidade:
/// a data é um domingo; os 2 hinos são diferentes; ninguém ocupa duas
/// funções no mesmo domingo. Confirmar gera um snapshot do conteúdo e
/// protege o domingo de regeneração (ver <see cref="GeradorEscala"/>).
/// </summary>
public sealed class EscalaDomingo
{
    private readonly List<AlocacaoEscalaDomingo> _assignments = [];

    private EscalaDomingo()
    {
        PalavraDoLider = string.Empty;
    }

    private EscalaDomingo(
        DateOnly data,
        string palavraDoLider,
        int primeiroHinoId,
        int segundoHinoId,
        IReadOnlyDictionary<Instrumento, int> alocacoes)
    {
        Date = data;
        PalavraDoLider = palavraDoLider;
        PrimeiroHinoId = primeiroHinoId;
        SegundoHinoId = segundoHinoId;
        Status = StatusEscala.Draft;
        ApplyAssignments(alocacoes);
    }

    /// <summary>Data do domingo (chave natural do plano).</summary>
    public DateOnly Date { get; private set; }

    public string PalavraDoLider { get; private set; }

    public int PrimeiroHinoId { get; private set; }

    public int SegundoHinoId { get; private set; }

    public StatusEscala Status { get; private set; }

    public IReadOnlyList<AlocacaoEscalaDomingo> Alocacoes => _assignments;

    /// <summary>Snapshot do conteúdo no momento da confirmação; nulo em rascunho.</summary>
    public SnapshotConfirmacao? Confirmacao { get; private set; }

    public bool EstaConfirmada => Status == StatusEscala.Confirmed;

    /// <summary>Os 2 hinos do domingo, na ordem de execução.</summary>
    public IReadOnlyList<int> HinosIds => [PrimeiroHinoId, SegundoHinoId];

    public static Result<EscalaDomingo> CriarRascunho(
        DateOnly data,
        string palavraDoLider,
        IReadOnlyList<int> hinosIds,
        IReadOnlyDictionary<Instrumento, int> alocacoes)
    {
        var erro = ValidateSunday(data)
            ?? ValidateHymnIds(hinosIds)
            ?? ValidateAssignments(alocacoes);
        if (erro is not null)
        {
            return Result.Failure<EscalaDomingo>(erro);
        }

        return Result.Success(
            new EscalaDomingo(data, palavraDoLider, hinosIds[0], hinosIds[1], alocacoes));
    }

    public Result SubstituirHinos(IReadOnlyList<int> hinosIds)
    {
        var erro = ValidateHymnIds(hinosIds);
        if (erro is not null)
        {
            return Result.Failure(erro);
        }

        PrimeiroHinoId = hinosIds[0];
        SegundoHinoId = hinosIds[1];
        return Result.Success();
    }

    public Result SubstituirAlocacoes(IReadOnlyDictionary<Instrumento, int> alocacoes)
    {
        var erro = ValidateAssignments(alocacoes);
        if (erro is not null)
        {
            return Result.Failure(erro);
        }

        ApplyAssignments(alocacoes);
        return Result.Success();
    }

    public void DefinirPalavraDoLider(string palavraDoLider) => PalavraDoLider = palavraDoLider;

    public int? MusicoPara(Instrumento instrumento) =>
        _assignments.FirstOrDefault(item => item.Instrumento == instrumento)?.MusicoId;

    /// <summary>Equipe como dicionário função → músico (só funções preenchidas).</summary>
    public IReadOnlyDictionary<Instrumento, int> AlocacoesPorInstrumento() =>
        _assignments.ToDictionary(item => item.Instrumento, item => item.MusicoId);

    /// <summary>
    /// Confirma o domingo: grava o snapshot do conteúdo atual e marca o
    /// plano como protegido contra regeneração do período.
    /// </summary>
    public void Confirmar(DateTimeOffset confirmadoEmUtc)
    {
        Status = StatusEscala.Confirmed;
        Confirmacao = new SnapshotConfirmacao(
            confirmadoEmUtc,
            PalavraDoLider,
            [PrimeiroHinoId, SegundoHinoId],
            AlocacoesPorInstrumento());
    }

    /// <summary>Volta o domingo para rascunho e descarta o snapshot.</summary>
    public void ReabrirRascunho()
    {
        Status = StatusEscala.Draft;
        Confirmacao = null;
    }

    private void ApplyAssignments(IReadOnlyDictionary<Instrumento, int> alocacoes)
    {
        _assignments.RemoveAll(item => !alocacoes.ContainsKey(item.Instrumento));
        foreach (var (instrumento, musicoId) in alocacoes)
        {
            var existente = _assignments.FirstOrDefault(item => item.Instrumento == instrumento);
            if (existente is null)
            {
                _assignments.Add(new AlocacaoEscalaDomingo(Date, instrumento, musicoId));
            }
            else
            {
                existente.AlterarMusico(musicoId);
            }
        }
    }

    private static Error? ValidateSunday(DateOnly data) =>
        data.DayOfWeek == DayOfWeek.Sunday
            ? null
            : Error.Validation("escala.not_sunday", "A data da escala deve ser um domingo.");

    private static Error? ValidateHymnIds(IReadOnlyList<int> hinosIds)
    {
        if (hinosIds.Count != 2)
        {
            return Error.Validation(
                "escala.hymn_ids_count",
                "O campo \"hinosIds\" deve ter exatamente 2 hinos.");
        }

        if (hinosIds[0] == hinosIds[1])
        {
            return Error.Validation(
                "escala.hymns_distinct",
                "Escolha 2 hinos diferentes para o domingo.");
        }

        return null;
    }

    private static Error? ValidateAssignments(IReadOnlyDictionary<Instrumento, int> alocacoes)
    {
        var usados = new HashSet<int>();
        foreach (var musicoId in alocacoes.Values)
        {
            if (!usados.Add(musicoId))
            {
                return Error.Validation(
                    "escala.double_instrument",
                    "A mesma pessoa não pode ocupar duas funções no mesmo domingo.");
            }
        }

        return null;
    }
}

/// <summary>Quem ocupa uma função em um domingo.</summary>
public sealed class AlocacaoEscalaDomingo
{
    private AlocacaoEscalaDomingo()
    {
    }

    public AlocacaoEscalaDomingo(DateOnly dataEscala, Instrumento instrumento, int musicoId)
    {
        DataEscala = dataEscala;
        Instrumento = instrumento;
        MusicoId = musicoId;
    }

    public DateOnly DataEscala { get; private set; }

    public Instrumento Instrumento { get; private set; }

    public int MusicoId { get; private set; }

    public void AlterarMusico(int musicoId) => MusicoId = musicoId;
}

/// <summary>
/// Registro imutável do que foi confirmado: palavra do líder, hinos, equipe
/// e instante da confirmação. Serve de prova do conteúdo confirmado e de
/// proteção contra regeneração acidental do período.
/// </summary>
public sealed class SnapshotConfirmacao
{
    private readonly List<int> _hymnIds = [];
    private readonly Dictionary<string, int> _assignments = [];

    private SnapshotConfirmacao()
    {
        PalavraDoLider = string.Empty;
    }

    public SnapshotConfirmacao(
        DateTimeOffset confirmadoEmUtc,
        string palavraDoLider,
        IEnumerable<int> hinosIds,
        IReadOnlyDictionary<Instrumento, int> alocacoes)
    {
        ConfirmadoEmUtc = confirmadoEmUtc;
        PalavraDoLider = palavraDoLider;
        _hymnIds.AddRange(hinosIds);
        foreach (var (instrumento, musicoId) in alocacoes)
        {
            _assignments[Instrumentos.ParaNome(instrumento)] = musicoId;
        }
    }

    public DateTimeOffset ConfirmadoEmUtc { get; private set; }

    public string PalavraDoLider { get; private set; }

    public IReadOnlyList<int> HinosIds => _hymnIds;

    /// <summary>Equipe confirmada, por nome da função.</summary>
    public IReadOnlyDictionary<string, int> Alocacoes => _assignments;
}
