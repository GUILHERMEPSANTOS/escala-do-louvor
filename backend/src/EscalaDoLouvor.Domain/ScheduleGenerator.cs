using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Entradas da geração de escalas. Os usos iniciais representam o
/// histórico fora do período gerado; os domingos confirmados dentro do
/// período são registrados pelo próprio gerador.
/// </summary>
public sealed record ScheduleGenerationInput(
    IReadOnlyList<Hymn> Hymns,
    IReadOnlyList<Musician> Musicians,
    IReadOnlyList<SundayPlan> ExistingPlans,
    IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> Unavailable,
    IReadOnlyDictionary<int, HymnUsage> InitialHymnUsage,
    IReadOnlyDictionary<int, MusicianUsage> InitialMusicianUsage);

/// <summary>
/// Geração de escalas: escolha dos 2 hinos (palavra do líder + equilíbrio
/// de uso + complementaridade) e rodízio justo da equipe. Porte fiel do
/// algoritmo original, incluindo a ordem dos critérios de desempate e a
/// preservação de domingos confirmados.
/// </summary>
public static class ScheduleGenerator
{
    /// <summary>
    /// Gera as escalas dos domingos pedidos. Domingos confirmados são
    /// preservados exatamente como estão; só os rascunhos são remontados.
    /// </summary>
    public static Result<IReadOnlyList<SundayPlan>> Generate(
        ScheduleGenerationInput input,
        IReadOnlyList<DateOnly> sundays,
        string leaderWords)
    {
        var existingByDate = input.ExistingPlans.ToDictionary(plan => plan.Date);
        var hymnUsage = input.Hymns.ToDictionary(
            hymn => hymn.Id,
            hymn => input.InitialHymnUsage.GetValueOrDefault(hymn.Id, HymnUsage.Empty));
        var musicianUsage = input.Musicians.ToDictionary(
            musician => musician.Id,
            musician => input.InitialMusicianUsage.GetValueOrDefault(
                musician.Id, MusicianUsage.Empty));

        var plans = new List<SundayPlan>();
        foreach (var date in sundays.OrderBy(sunday => sunday))
        {
            if (existingByDate.TryGetValue(date, out var existing) && existing.IsConfirmed)
            {
                plans.Add(existing);
                RegisterUsage(existing, hymnUsage, musicianUsage);
                continue;
            }

            var picked = PickHymns(input.Hymns, hymnUsage, leaderWords);
            if (picked.IsFailure)
            {
                return Result.Failure<IReadOnlyList<SundayPlan>>(picked.Error!);
            }

            var created = SundayPlan.CreateDraft(
                date,
                leaderWords,
                picked.Value,
                BuildTeam(input.Musicians, musicianUsage, date, input.Unavailable));
            if (created.IsFailure)
            {
                return Result.Failure<IReadOnlyList<SundayPlan>>(created.Error!);
            }

            plans.Add(created.Value);
            RegisterUsage(created.Value, hymnUsage, musicianUsage);
        }

        return Result.Success<IReadOnlyList<SundayPlan>>(plans);
    }

    /// <summary>
    /// Escolhe 2 hinos para um domingo. A pontuação combina o casamento com
    /// a palavra do líder, o equilíbrio de uso no período e, no segundo
    /// hino, a complementaridade temática com o primeiro.
    /// </summary>
    public static Result<IReadOnlyList<int>> PickHymns(
        IReadOnlyList<Hymn> hymns,
        IReadOnlyDictionary<int, HymnUsage> usage,
        string leaderWords)
    {
        if (hymns.Count < 2)
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "hymns.min_repertoire",
                "São necessários pelo menos 2 hinos no repertório."));
        }

        HymnUsage UsageOf(Hymn hymn) => usage.GetValueOrDefault(hymn.Id, HymnUsage.Empty);
        int ScoreOf(Hymn hymn) => LeaderWordMatcher.Score(hymn, leaderWords);
        int PointsOf(Hymn hymn) => ScoreOf(hymn) - UsageOf(hymn).TimesUsed;
        string LastUsedKey(Hymn hymn) =>
            UsageOf(hymn).LastUsedDate?.ToString("yyyy-MM-dd") ?? string.Empty;

        // OrderBy é estável, como o sort do JavaScript: empates totais
        // mantêm a ordem original do repertório.
        var ranked = hymns
            .OrderByDescending(PointsOf)
            .ThenByDescending(ScoreOf)
            .ThenBy(LastUsedKey, StringComparer.Ordinal)
            .ToList();
        var first = ranked[0];

        var firstKeywords = first.Keywords
            .Select(TextNormalizer.Normalize)
            .ToHashSet(StringComparer.Ordinal);
        int SharedKeywords(Hymn hymn) => hymn.Keywords.Count(
            keyword => firstKeywords.Contains(TextNormalizer.Normalize(keyword)));

        var second = ranked
            .Skip(1)
            .OrderByDescending(PointsOf)
            .ThenByDescending(SharedKeywords)
            .ThenByDescending(ScoreOf)
            .ThenBy(LastUsedKey, StringComparer.Ordinal)
            .First();

        return Result.Success<IReadOnlyList<int>>([first.Id, second.Id]);
    }

    /// <summary>
    /// Monta a equipe de um domingo em rodízio: quando há mais de uma
    /// pessoa para a função, escolhe quem foi escalado menos vezes (e há
    /// mais tempo). Ninguém ocupa duas funções e indisponíveis ficam fora.
    /// </summary>
    public static IReadOnlyDictionary<Instrument, int> BuildTeam(
        IReadOnlyList<Musician> musicians,
        IReadOnlyDictionary<int, MusicianUsage> usage,
        DateOnly date,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> unavailable)
    {
        var assignments = new Dictionary<Instrument, int>();
        var alreadyAssigned = new HashSet<int>();

        foreach (var instrument in Instruments.All)
        {
            var chosen = musicians
                .Where(musician =>
                    musician.Plays(instrument)
                    && !alreadyAssigned.Contains(musician.Id)
                    && !(unavailable.TryGetValue(musician.Id, out var dates)
                        && dates.Contains(date)))
                .OrderBy(musician =>
                    usage.GetValueOrDefault(musician.Id, MusicianUsage.Empty).TimesScheduled)
                .ThenBy(
                    musician => usage.GetValueOrDefault(musician.Id, MusicianUsage.Empty)
                        .LastScheduledDate?.ToString("yyyy-MM-dd") ?? string.Empty,
                    StringComparer.Ordinal)
                .FirstOrDefault();

            if (chosen is not null)
            {
                assignments[instrument] = chosen.Id;
                alreadyAssigned.Add(chosen.Id);
            }
        }

        return assignments;
    }

    private static void RegisterUsage(
        SundayPlan plan,
        Dictionary<int, HymnUsage> hymnUsage,
        Dictionary<int, MusicianUsage> musicianUsage)
    {
        foreach (var hymnId in plan.HymnIds)
        {
            var current = hymnUsage.GetValueOrDefault(hymnId, HymnUsage.Empty);
            hymnUsage[hymnId] = new HymnUsage(current.TimesUsed + 1, plan.Date);
        }

        foreach (var musicianId in plan.AssignmentsByInstrument().Values)
        {
            var current = musicianUsage.GetValueOrDefault(musicianId, MusicianUsage.Empty);
            musicianUsage[musicianId] =
                new MusicianUsage(current.TimesScheduled + 1, plan.Date);
        }
    }
}
