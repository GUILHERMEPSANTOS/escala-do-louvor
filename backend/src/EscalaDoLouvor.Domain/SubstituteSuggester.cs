namespace EscalaDoLouvor.Domain;

/// <summary>Sugestão de substituto para uma função em um domingo.</summary>
public static class SubstituteSuggester
{
    /// <summary>
    /// Sugere quem pode substituir uma função num domingo: toca a função,
    /// não está escalado em outra função no dia, não está indisponível nem
    /// recusou, e é quem foi escalado menos vezes (rodízio justo).
    /// </summary>
    public static Musician? Suggest(AssistantContext context, DateOnly date, Instrument instrument)
    {
        var plan = context.PlanByDate(date);
        var assigned = plan is null
            ? new HashSet<int>()
            : plan.AssignmentsByInstrument().Values.ToHashSet();

        return context.Musicians
            .Where(musician =>
                musician.Plays(instrument)
                && !assigned.Contains(musician.Id)
                && !context.IsUnavailable(musician.Id, date)
                && !context.CannotDates(musician.Id).Contains(date))
            .OrderBy(musician => context.ScheduledCount(musician.Id))
            .FirstOrDefault();
    }
}
