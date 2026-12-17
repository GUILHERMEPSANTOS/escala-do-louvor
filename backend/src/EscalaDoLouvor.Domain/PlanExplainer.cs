namespace EscalaDoLouvor.Domain;

/// <summary>Explicações em linguagem simples: "Por que esta escala?".</summary>
public static class PlanExplainer
{
    public static IReadOnlyList<string> ExplainPlan(AssistantContext context, DateOnly date)
    {
        var plan = context.PlanByDate(date);
        if (plan is null)
        {
            return ["Este domingo ainda não foi montado."];
        }

        var lines = new List<string>();
        lines.AddRange(plan.HymnIds.Select(hymnId => ExplainHymnChoice(context, plan, hymnId)));
        lines.AddRange(Instruments.All.Select(
            instrument => ExplainMusicianChoice(context, plan, instrument)));
        return lines;
    }

    public static string ExplainHymnChoice(AssistantContext context, SundayPlan plan, int hymnId)
    {
        var hymn = context.HymnById(hymnId);
        if (hymn is null)
        {
            return "Hino não encontrado no repertório.";
        }

        var reasons = new List<string>();
        var score = LeaderWordMatcher.Score(hymn, plan.LeaderWords);
        if (score > 0 && plan.LeaderWords.Trim() != string.Empty)
        {
            reasons.Add($"combina com a palavra do líder \"{plan.LeaderWords.Trim()}\"");
        }

        var earlier = context.OrderedPlans()
            .Where(item => item.Date < plan.Date && item.HymnIds.Contains(hymnId))
            .ToList();
        var last = earlier.LastOrDefault();
        if (last is null)
        {
            reasons.Add("ainda não tinha sido cantado no período");
        }
        else
        {
            var weeks = WeeksBetween(last.Date, plan.Date);
            reasons.Add(weeks <= 1
                ? "foi cantado no domingo anterior"
                : $"não era cantado há {weeks} semanas");
        }

        reasons.Add($"foi usado {context.HymnCount(hymnId)} vez(es) no período");
        return $"\"{hymn.Title}\": {string.Join("; ", reasons)}.";
    }

    public static string ExplainMusicianChoice(
        AssistantContext context,
        SundayPlan plan,
        Instrument instrument)
    {
        var musicianId = plan.MusicianFor(instrument);
        if (musicianId is null)
        {
            return $"{Instruments.ToName(instrument)}: ninguém escalado.";
        }

        var name = context.MusicianById(musicianId.Value)?.Name ?? "Alguém";
        var earlier = context.OrderedPlans()
            .Where(item => item.Date < plan.Date
                && item.AssignmentsByInstrument().Values.Contains(musicianId.Value))
            .ToList();
        var last = earlier.LastOrDefault();
        var rest = last is null
            ? "ainda não tinha tocado no período"
            : $"descansou desde {ProblemDetector.FormatDate(last.Date)}";
        return $"{Instruments.ToName(instrument)}: {name} — rodízio justo ({context.ScheduledCount(musicianId.Value)} domingo(s) no período; {rest}).";
    }

    private static int WeeksBetween(DateOnly from, DateOnly to) =>
        Math.Max(0, (int)Math.Round((to.DayNumber - from.DayNumber) / 7.0));
}
