namespace EscalaDoLouvor.Domain;

/// <summary>Uso acumulado de um hino nas escalas consideradas.</summary>
public sealed record HymnUsage(int TimesUsed, DateOnly? LastUsedDate)
{
    public static HymnUsage Empty { get; } = new(0, null);
}

/// <summary>Escalações acumuladas de uma pessoa nas escalas consideradas.</summary>
public sealed record MusicianUsage(int TimesScheduled, DateOnly? LastScheduledDate)
{
    public static MusicianUsage Empty { get; } = new(0, null);
}

/// <summary>
/// Contadores derivados das escalas: quantas vezes cada hino foi cantado e
/// cada pessoa foi escalada, e quando foi a última vez. São calculados a
/// partir dos planos (nunca gravados), para não divergirem da escala real.
/// </summary>
public static class ScheduleUsage
{
    public static IReadOnlyDictionary<int, HymnUsage> HymnUsageFrom(
        IEnumerable<SundayPlan> plans)
    {
        var usage = new Dictionary<int, HymnUsage>();
        foreach (var plan in plans.OrderBy(plan => plan.Date))
        {
            foreach (var hymnId in plan.HymnIds)
            {
                var current = usage.GetValueOrDefault(hymnId, HymnUsage.Empty);
                usage[hymnId] = new HymnUsage(current.TimesUsed + 1, plan.Date);
            }
        }

        return usage;
    }

    public static IReadOnlyDictionary<int, MusicianUsage> MusicianUsageFrom(
        IEnumerable<SundayPlan> plans)
    {
        var usage = new Dictionary<int, MusicianUsage>();
        foreach (var plan in plans.OrderBy(plan => plan.Date))
        {
            foreach (var musicianId in plan.AssignmentsByInstrument().Values)
            {
                var current = usage.GetValueOrDefault(musicianId, MusicianUsage.Empty);
                usage[musicianId] = new MusicianUsage(current.TimesScheduled + 1, plan.Date);
            }
        }

        return usage;
    }
}
