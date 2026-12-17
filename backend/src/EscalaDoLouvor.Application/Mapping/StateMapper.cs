using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.Application.Mapping;

/// <summary>
/// Traduz entidades do domínio para os DTOs do contrato HTTP e monta o
/// contexto do assistente. Os contadores exibidos são derivados das
/// escalas aqui, no momento da leitura.
/// </summary>
public static class StateMapper
{
    public static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd");

    public static HymnDto ToDto(Hymn hymn, IReadOnlyDictionary<int, HymnUsage> usage)
    {
        var hymnUsage = usage.GetValueOrDefault(hymn.Id, HymnUsage.Empty);
        return new HymnDto(
            hymn.Id,
            hymn.Title,
            hymn.MusicalKey,
            hymn.ReferenceKey,
            hymn.Lyrics,
            hymn.Keywords.ToList(),
            hymnUsage.TimesUsed,
            hymnUsage.LastUsedDate is { } last ? FormatDate(last) : null);
    }

    public static MusicianDto ToDto(
        Musician musician,
        IReadOnlyDictionary<int, MusicianUsage> usage)
    {
        var musicianUsage = usage.GetValueOrDefault(musician.Id, MusicianUsage.Empty);
        return new MusicianDto(
            musician.Id,
            musician.Name,
            musician.Instruments.Select(Instruments.ToName).ToList(),
            musicianUsage.TimesScheduled,
            musicianUsage.LastScheduledDate is { } last ? FormatDate(last) : null);
    }

    public static SundayPlanDto ToDto(SundayPlan plan)
    {
        var assignments = new Dictionary<string, int>();
        foreach (var instrument in Instruments.All)
        {
            if (plan.MusicianFor(instrument) is { } musicianId)
            {
                assignments[Instruments.ToName(instrument)] = musicianId;
            }
        }

        return new SundayPlanDto(
            FormatDate(plan.Date),
            plan.LeaderWords,
            plan.HymnIds.ToList(),
            assignments,
            plan.IsConfirmed ? "confirmed" : "draft");
    }

    public static VolunteerResponseDto ToDto(VolunteerResponse response) => new(
        FormatDate(response.Date),
        response.MusicianId,
        Instruments.ToName(response.Instrument),
        response.Status == ResponseStatus.Can ? "can" : "cannot");

    public static ProblemDto ToDto(Problem problem) => new(
        problem.Kind,
        problem.Date is { } date ? FormatDate(date) : null,
        problem.Title,
        problem.Detail,
        problem.Fix is null
            ? null
            : new ProblemFixDto(
                problem.Fix.Kind,
                FormatDate(problem.Fix.Date),
                problem.Fix.Instrument is { } instrument
                    ? Instruments.ToName(instrument)
                    : null,
                problem.Fix.MusicianId,
                problem.Fix.Label));

    public static AppStateDto ToAppState(
        IReadOnlyList<Hymn> hymns,
        IReadOnlyList<Musician> musicians,
        IReadOnlyList<SundayPlan> plans,
        IReadOnlyList<VolunteerResponse> responses)
    {
        var hymnUsage = ScheduleUsage.HymnUsageFrom(plans);
        var musicianUsage = ScheduleUsage.MusicianUsageFrom(plans);

        var unavailable = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var musician in musicians)
        {
            var dates = musician.Unavailabilities
                .Select(item => item.Date)
                .OrderBy(date => date)
                .Select(FormatDate)
                .ToList();
            if (dates.Count > 0)
            {
                unavailable[musician.Id.ToString()] = dates;
            }
        }

        return new AppStateDto(
            hymns.Select(hymn => ToDto(hymn, hymnUsage)).ToList(),
            musicians.Select(musician => ToDto(musician, musicianUsage)).ToList(),
            plans.OrderBy(plan => plan.Date).Select(ToDto).ToList(),
            unavailable,
            responses.Select(ToDto).ToList());
    }

    public static IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> UnavailableMap(
        IReadOnlyList<Musician> musicians) =>
        musicians.ToDictionary(
            musician => musician.Id,
            musician => (IReadOnlySet<DateOnly>)musician.Unavailabilities
                .Select(item => item.Date)
                .ToHashSet());

    public static AssistantContext ToAssistantContext(
        IReadOnlyList<Hymn> hymns,
        IReadOnlyList<Musician> musicians,
        IReadOnlyList<SundayPlan> plans,
        IReadOnlyList<VolunteerResponse> responses,
        DateOnly today) =>
        new(hymns, musicians, plans, UnavailableMap(musicians), responses, today);
}
