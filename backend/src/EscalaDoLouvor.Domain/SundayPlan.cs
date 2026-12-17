using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>Status de um domingo da escala.</summary>
public enum PlanStatus
{
    Draft,
    Confirmed,
}

/// <summary>
/// Domingo da escala: exatamente 2 hinos, equipe por função e palavra do
/// líder. Invariantes garantidas pela entidade:
/// a data é um domingo; os 2 hinos são diferentes; ninguém ocupa duas
/// funções no mesmo domingo. Confirmar gera um snapshot do conteúdo e
/// protege o domingo de regeneração (ver <see cref="ScheduleGenerator"/>).
/// </summary>
public sealed class SundayPlan
{
    private readonly List<SundayPlanAssignment> _assignments = [];

    private SundayPlan()
    {
        LeaderWords = string.Empty;
    }

    private SundayPlan(
        DateOnly date,
        string leaderWords,
        int firstHymnId,
        int secondHymnId,
        IReadOnlyDictionary<Instrument, int> assignments)
    {
        Date = date;
        LeaderWords = leaderWords;
        FirstHymnId = firstHymnId;
        SecondHymnId = secondHymnId;
        Status = PlanStatus.Draft;
        ApplyAssignments(assignments);
    }

    /// <summary>Data do domingo (chave natural do plano).</summary>
    public DateOnly Date { get; private set; }

    public string LeaderWords { get; private set; }

    public int FirstHymnId { get; private set; }

    public int SecondHymnId { get; private set; }

    public PlanStatus Status { get; private set; }

    public IReadOnlyList<SundayPlanAssignment> Assignments => _assignments;

    /// <summary>Snapshot do conteúdo no momento da confirmação; nulo em rascunho.</summary>
    public ConfirmationSnapshot? Confirmation { get; private set; }

    public bool IsConfirmed => Status == PlanStatus.Confirmed;

    /// <summary>Os 2 hinos do domingo, na ordem de execução.</summary>
    public IReadOnlyList<int> HymnIds => [FirstHymnId, SecondHymnId];

    public static Result<SundayPlan> CreateDraft(
        DateOnly date,
        string leaderWords,
        IReadOnlyList<int> hymnIds,
        IReadOnlyDictionary<Instrument, int> assignments)
    {
        var error = ValidateSunday(date)
            ?? ValidateHymnIds(hymnIds)
            ?? ValidateAssignments(assignments);
        if (error is not null)
        {
            return Result.Failure<SundayPlan>(error);
        }

        return Result.Success(
            new SundayPlan(date, leaderWords, hymnIds[0], hymnIds[1], assignments));
    }

    public Result ReplaceHymns(IReadOnlyList<int> hymnIds)
    {
        var error = ValidateHymnIds(hymnIds);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        FirstHymnId = hymnIds[0];
        SecondHymnId = hymnIds[1];
        return Result.Success();
    }

    public Result ReplaceAssignments(IReadOnlyDictionary<Instrument, int> assignments)
    {
        var error = ValidateAssignments(assignments);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        ApplyAssignments(assignments);
        return Result.Success();
    }

    public void SetLeaderWords(string leaderWords) => LeaderWords = leaderWords;

    public int? MusicianFor(Instrument instrument) =>
        _assignments.FirstOrDefault(item => item.Instrument == instrument)?.MusicianId;

    /// <summary>Equipe como dicionário função → músico (só funções preenchidas).</summary>
    public IReadOnlyDictionary<Instrument, int> AssignmentsByInstrument() =>
        _assignments.ToDictionary(item => item.Instrument, item => item.MusicianId);

    /// <summary>
    /// Confirma o domingo: grava o snapshot do conteúdo atual e marca o
    /// plano como protegido contra regeneração do período.
    /// </summary>
    public void Confirm(DateTimeOffset confirmedAtUtc)
    {
        Status = PlanStatus.Confirmed;
        Confirmation = new ConfirmationSnapshot(
            confirmedAtUtc,
            LeaderWords,
            [FirstHymnId, SecondHymnId],
            AssignmentsByInstrument());
    }

    /// <summary>Volta o domingo para rascunho e descarta o snapshot.</summary>
    public void ReopenDraft()
    {
        Status = PlanStatus.Draft;
        Confirmation = null;
    }

    private void ApplyAssignments(IReadOnlyDictionary<Instrument, int> assignments)
    {
        _assignments.RemoveAll(item => !assignments.ContainsKey(item.Instrument));
        foreach (var (instrument, musicianId) in assignments)
        {
            var existing = _assignments.FirstOrDefault(item => item.Instrument == instrument);
            if (existing is null)
            {
                _assignments.Add(new SundayPlanAssignment(Date, instrument, musicianId));
            }
            else
            {
                existing.ChangeMusician(musicianId);
            }
        }
    }

    private static Error? ValidateSunday(DateOnly date) =>
        date.DayOfWeek == DayOfWeek.Sunday
            ? null
            : Error.Validation("plan.not_sunday", "A data da escala deve ser um domingo.");

    private static Error? ValidateHymnIds(IReadOnlyList<int> hymnIds)
    {
        if (hymnIds.Count != 2)
        {
            return Error.Validation(
                "plan.hymn_ids_count",
                "O campo \"hymnIds\" deve ter exatamente 2 hinos.");
        }

        if (hymnIds[0] == hymnIds[1])
        {
            return Error.Validation(
                "plan.hymns_distinct",
                "Escolha 2 hinos diferentes para o domingo.");
        }

        return null;
    }

    private static Error? ValidateAssignments(IReadOnlyDictionary<Instrument, int> assignments)
    {
        var used = new HashSet<int>();
        foreach (var musicianId in assignments.Values)
        {
            if (!used.Add(musicianId))
            {
                return Error.Validation(
                    "plan.double_instrument",
                    "A mesma pessoa não pode ocupar duas funções no mesmo domingo.");
            }
        }

        return null;
    }
}

/// <summary>Quem ocupa uma função em um domingo.</summary>
public sealed class SundayPlanAssignment
{
    private SundayPlanAssignment()
    {
    }

    public SundayPlanAssignment(DateOnly planDate, Instrument instrument, int musicianId)
    {
        PlanDate = planDate;
        Instrument = instrument;
        MusicianId = musicianId;
    }

    public DateOnly PlanDate { get; private set; }

    public Instrument Instrument { get; private set; }

    public int MusicianId { get; private set; }

    public void ChangeMusician(int musicianId) => MusicianId = musicianId;
}

/// <summary>
/// Registro imutável do que foi confirmado: palavra do líder, hinos, equipe
/// e instante da confirmação. Serve de prova do conteúdo confirmado e de
/// proteção contra regeneração acidental do período.
/// </summary>
public sealed class ConfirmationSnapshot
{
    private readonly List<int> _hymnIds = [];
    private readonly Dictionary<string, int> _assignments = [];

    private ConfirmationSnapshot()
    {
        LeaderWords = string.Empty;
    }

    public ConfirmationSnapshot(
        DateTimeOffset confirmedAtUtc,
        string leaderWords,
        IEnumerable<int> hymnIds,
        IReadOnlyDictionary<Instrument, int> assignments)
    {
        ConfirmedAtUtc = confirmedAtUtc;
        LeaderWords = leaderWords;
        _hymnIds.AddRange(hymnIds);
        foreach (var (instrument, musicianId) in assignments)
        {
            _assignments[Instruments.ToName(instrument)] = musicianId;
        }
    }

    public DateTimeOffset ConfirmedAtUtc { get; private set; }

    public string LeaderWords { get; private set; }

    public IReadOnlyList<int> HymnIds => _hymnIds;

    /// <summary>Equipe confirmada, por nome da função.</summary>
    public IReadOnlyDictionary<string, int> Assignments => _assignments;
}
