namespace EscalaDoLouvor.Domain;

/// <summary>Tipos de problema detectados pelo assistente (mesmos códigos do cliente).</summary>
public static class ProblemKinds
{
    public const string UnavailableScheduled = "unavailable-scheduled";
    public const string DeclinedScheduled = "declined-scheduled";
    public const string DoubleInstrument = "double-instrument";
    public const string EmptyInstrument = "empty-instrument";
    public const string HymnMissingKey = "hymn-missing-key";
    public const string HymnRepeated = "hymn-repeated";
    public const string MusicianOverloaded = "musician-overloaded";
    public const string UnconfirmedSoon = "unconfirmed-soon";
}

/// <summary>Conserto em um toque oferecido junto de um problema.</summary>
public sealed record ProblemFix(
    string Kind,
    DateOnly Date,
    Instrument? Instrument,
    int? MusicianId,
    string Label)
{
    public const string SubstituteKind = "substitute";
    public const string ConfirmPlanKind = "confirm-plan";
}

/// <summary>Problema encontrado na escala, com explicação e conserto quando há.</summary>
public sealed record Problem(
    string Kind,
    DateOnly? Date,
    string Title,
    string Detail,
    ProblemFix? Fix);

/// <summary>
/// Detecta problemas da escala e, quando dá, oferece o conserto em um
/// toque. Nada é alterado aqui: a decisão continua sendo da pessoa.
/// </summary>
public static class ProblemDetector
{
    public static IReadOnlyList<Problem> Detect(AssistantContext context)
    {
        var problems = new List<Problem>();
        var plans = context.OrderedPlans();

        foreach (var plan in plans)
        {
            DetectPlanProblems(context, plan, problems);
        }

        DetectMissingKeys(context, problems);
        DetectRepeatedHymns(context, plans, problems);
        DetectOverload(context, plans, problems);
        return problems;
    }

    private static void DetectPlanProblems(
        AssistantContext context,
        SundayPlan plan,
        List<Problem> problems)
    {
        var dateText = FormatDate(plan.Date);
        var seen = new Dictionary<int, Instrument>();

        foreach (var instrument in Instruments.All)
        {
            var musicianId = plan.MusicianFor(instrument);
            if (musicianId is null)
            {
                var hasCandidate = context.Musicians.Any(
                    musician => musician.Plays(instrument));
                if (hasCandidate)
                {
                    problems.Add(new Problem(
                        ProblemKinds.EmptyInstrument,
                        plan.Date,
                        $"{Instruments.ToName(instrument)} sem ninguém em {dateText}",
                        $"O domingo {dateText} está sem {Instruments.ToName(instrument).ToLowerInvariant()}.",
                        SubstituteFix(context, plan.Date, instrument)));
                }

                continue;
            }

            var name = context.MusicianById(musicianId.Value)?.Name ?? "Alguém";

            if (seen.TryGetValue(musicianId.Value, out var previousInstrument))
            {
                problems.Add(new Problem(
                    ProblemKinds.DoubleInstrument,
                    plan.Date,
                    $"{name} em duas funções em {dateText}",
                    $"{name} está em {Instruments.ToName(previousInstrument)} e {Instruments.ToName(instrument)} no mesmo domingo.",
                    SubstituteFix(context, plan.Date, instrument)));
            }

            seen[musicianId.Value] = instrument;

            if (context.IsUnavailable(musicianId.Value, plan.Date))
            {
                problems.Add(new Problem(
                    ProblemKinds.UnavailableScheduled,
                    plan.Date,
                    $"{name} está indisponível em {dateText}",
                    $"{name} marcou que não pode em {dateText}, mas está escalado em {Instruments.ToName(instrument)}.",
                    SubstituteFix(context, plan.Date, instrument)));
            }

            if (context.CannotDates(musicianId.Value).Contains(plan.Date))
            {
                problems.Add(new Problem(
                    ProblemKinds.DeclinedScheduled,
                    plan.Date,
                    $"{name} avisou que não pode em {dateText}",
                    $"{name} respondeu \"Não posso\" para {Instruments.ToName(instrument)} em {dateText}.",
                    SubstituteFix(context, plan.Date, instrument)));
            }
        }

        if (plan.Status == PlanStatus.Draft && plan.Date >= context.Today)
        {
            var days = plan.Date.DayNumber - context.Today.DayNumber;
            if (days <= 7)
            {
                problems.Add(new Problem(
                    ProblemKinds.UnconfirmedSoon,
                    plan.Date,
                    $"Domingo {dateText} ainda é rascunho",
                    "Falta menos de uma semana e a escala ainda não foi confirmada. A equipe ainda não foi avisada.",
                    new ProblemFix(
                        ProblemFix.ConfirmPlanKind,
                        plan.Date,
                        null,
                        null,
                        "Confirmar este domingo")));
            }
        }
    }

    private static void DetectMissingKeys(AssistantContext context, List<Problem> problems)
    {
        foreach (var hymn in context.Hymns)
        {
            if (hymn.MusicalKey == string.Empty && context.HymnCount(hymn.Id) > 0)
            {
                problems.Add(new Problem(
                    ProblemKinds.HymnMissingKey,
                    null,
                    $"\"{hymn.Title}\" está sem tom definido",
                    $"O hino \"{hymn.Title}\" já está em escalas, mas o tom da equipe ainda não foi definido.",
                    null));
            }
        }
    }

    private static void DetectRepeatedHymns(
        AssistantContext context,
        IReadOnlyList<SundayPlan> plans,
        List<Problem> problems)
    {
        for (var i = 1; i < plans.Count; i++)
        {
            var previous = plans[i - 1];
            var current = plans[i];
            foreach (var hymnId in current.HymnIds)
            {
                if (!previous.HymnIds.Contains(hymnId))
                {
                    continue;
                }

                var hymn = context.HymnById(hymnId);
                problems.Add(new Problem(
                    ProblemKinds.HymnRepeated,
                    current.Date,
                    $"\"{hymn?.Title ?? "Hino"}\" repetido em domingos seguidos",
                    $"\"{hymn?.Title ?? "O hino"}\" tocou em {FormatDate(previous.Date)} e de novo em {FormatDate(current.Date)}.",
                    null));
            }
        }
    }

    private static void DetectOverload(
        AssistantContext context,
        IReadOnlyList<SundayPlan> plans,
        List<Problem> problems)
    {
        foreach (var musician in context.Musicians)
        {
            var streak = 0;
            var maxStreak = 0;
            foreach (var plan in plans)
            {
                if (plan.AssignmentsByInstrument().Values.Contains(musician.Id))
                {
                    streak++;
                    maxStreak = Math.Max(maxStreak, streak);
                }
                else
                {
                    streak = 0;
                }
            }

            if (maxStreak >= 4)
            {
                problems.Add(new Problem(
                    ProblemKinds.MusicianOverloaded,
                    null,
                    $"{musician.Name} está sobrecarregado",
                    $"{musician.Name} está escalado em {maxStreak} domingos seguidos ({context.ScheduledCount(musician.Id)} no período). Vale dar um descanso.",
                    null));
            }
        }
    }

    private static ProblemFix? SubstituteFix(
        AssistantContext context,
        DateOnly date,
        Instrument instrument)
    {
        var substitute = SubstituteSuggester.Suggest(context, date, instrument);
        return substitute is null
            ? null
            : new ProblemFix(
                ProblemFix.SubstituteKind,
                date,
                instrument,
                substitute.Id,
                $"Trocar por {substitute.Name}");
    }

    internal static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd");
}
