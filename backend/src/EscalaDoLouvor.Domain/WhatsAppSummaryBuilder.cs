namespace EscalaDoLouvor.Domain;

/// <summary>Resumo da escala pronto para enviar à equipe no WhatsApp.</summary>
public static class WhatsAppSummaryBuilder
{
    public static string Build(AssistantContext context, DateOnly date)
    {
        var plan = context.PlanByDate(date);
        if (plan is null)
        {
            return "Este domingo ainda não foi montado.";
        }

        var hymnLines = plan.HymnIds.Select((id, index) =>
        {
            var hymn = context.HymnById(id);
            var key = hymn is not null && hymn.MusicalKey != string.Empty
                ? $"tom {hymn.MusicalKey}"
                : "tom a definir";
            return $"{index + 1}. {hymn?.Title ?? "Hino"} — {key}";
        });

        var teamLines = Instruments.All.Select(instrument =>
        {
            var id = plan.MusicianFor(instrument);
            var name = id is null
                ? "—"
                : context.MusicianById(id.Value)?.Name ?? "—";
            return $"- {Instruments.ToName(instrument)}: {name}";
        });

        var lines = new List<string>
        {
            $"Pessoal, a escala deste domingo ({ProblemDetector.FormatDate(plan.Date)}) está {(plan.IsConfirmed ? "confirmada" : "em rascunho")}:",
            string.Empty,
            "Hinos e tons",
        };
        lines.AddRange(hymnLines);
        lines.Add(string.Empty);
        lines.Add("Equipe");
        lines.AddRange(teamLines);
        lines.Add(string.Empty);
        lines.Add("Se alguém não puder tocar/cantar neste domingo, me avisa para eu ajustar a escala. Obrigado!");
        return string.Join("\n", lines);
    }
}
