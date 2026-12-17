namespace EscalaDoLouvor.Domain;

/// <summary>
/// Fotografia dos dados que o assistente consulta: repertório, equipe,
/// escalas, indisponibilidades, respostas e a data de hoje (injetada para
/// os testes serem determinísticos).
/// </summary>
public sealed record AssistantContext(
    IReadOnlyList<Hymn> Hymns,
    IReadOnlyList<Musician> Musicians,
    IReadOnlyList<SundayPlan> Plans,
    IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> Unavailable,
    IReadOnlyList<VolunteerResponse> Responses,
    DateOnly Today)
{
    public Hymn? HymnById(int id) => Hymns.FirstOrDefault(hymn => hymn.Id == id);

    public Musician? MusicianById(int id) =>
        Musicians.FirstOrDefault(musician => musician.Id == id);

    public SundayPlan? PlanByDate(DateOnly date) =>
        Plans.FirstOrDefault(plan => plan.Date == date);

    public IReadOnlyList<SundayPlan> OrderedPlans() =>
        Plans.OrderBy(plan => plan.Date).ToList();

    /// <summary>Quantos domingos a pessoa aparece nas escalas do contexto.</summary>
    public int ScheduledCount(int musicianId) => Plans.Count(
        plan => plan.AssignmentsByInstrument().Values.Contains(musicianId));

    /// <summary>Quantas vezes o hino aparece nas escalas do contexto.</summary>
    public int HymnCount(int hymnId) => Plans.Count(plan => plan.HymnIds.Contains(hymnId));

    /// <summary>Datas em que a pessoa respondeu "Não posso".</summary>
    public IReadOnlySet<DateOnly> CannotDates(int musicianId) => Responses
        .Where(response =>
            response.MusicianId == musicianId && response.Status == ResponseStatus.Cannot)
        .Select(response => response.Date)
        .ToHashSet();

    public bool IsUnavailable(int musicianId, DateOnly date) =>
        Unavailable.TryGetValue(musicianId, out var dates) && dates.Contains(date);
}
