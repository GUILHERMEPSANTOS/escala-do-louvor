namespace EscalaDoLouvor.Domain;

/// <summary>Explicações em linguagem simples: "Por que esta escala?".</summary>
public static class ExplicadorEscala
{
    public static IReadOnlyList<string> ExplicarEscala(ContextoAssistente contexto, DateOnly date)
    {
        var plan = contexto.EscalaPorData(date);
        if (plan is null)
        {
            return ["Este domingo ainda não foi montado."];
        }

        var lines = new List<string>();
        lines.AddRange(plan.HinosIds.Select(hinoId => ExplicarEscolhaHino(contexto, plan, hinoId)));
        lines.AddRange(Instrumentos.All.Select(
            instrumento => ExplicarEscolhaMusico(contexto, plan, instrumento)));
        return lines;
    }

    public static string ExplicarEscolhaHino(ContextoAssistente contexto, EscalaDomingo plan, int hinoId)
    {
        var hino = contexto.HinoPorId(hinoId);
        if (hino is null)
        {
            return "Hino não encontrado no repertório.";
        }

        var reasons = new List<string>();
        var score = CombinadorPalavraDoLider.Score(hino, plan.PalavraDoLider);
        if (score > 0 && plan.PalavraDoLider.Trim() != string.Empty)
        {
            reasons.Add($"combina com a palavra do líder \"{plan.PalavraDoLider.Trim()}\"");
        }

        var earlier = contexto.EscalasOrdenadas()
            .Where(item => item.Date < plan.Date && item.HinosIds.Contains(hinoId))
            .ToList();
        var last = earlier.LastOrDefault();
        if (last is null)
        {
            reasons.Add("ainda não tinha sido cantado no período");
        }
        else
        {
            var weeks = SemanasEntre(last.Date, plan.Date);
            reasons.Add(weeks <= 1
                ? "foi cantado no domingo anterior"
                : $"não era cantado há {weeks} semanas");
        }

        reasons.Add($"foi usado {contexto.ContagemHino(hinoId)} vez(es) no período");
        return $"\"{hino.Titulo}\": {string.Join("; ", reasons)}.";
    }

    public static string ExplicarEscolhaMusico(
        ContextoAssistente contexto,
        EscalaDomingo plan,
        Instrumento instrumento)
    {
        var musicoId = plan.MusicoPara(instrumento);
        if (musicoId is null)
        {
            return $"{Instrumentos.ParaNome(instrumento)}: ninguém escalado.";
        }

        var name = contexto.MusicoPorId(musicoId.Value)?.Name ?? "Alguém";
        var earlier = contexto.EscalasOrdenadas()
            .Where(item => item.Date < plan.Date
                && item.AlocacoesPorInstrumento().Values.Contains(musicoId.Value))
            .ToList();
        var last = earlier.LastOrDefault();
        var rest = last is null
            ? "ainda não tinha tocado no período"
            : $"descansou desde {DetectorProblemas.FormatarData(last.Date)}";
        return $"{Instrumentos.ParaNome(instrumento)}: {name} — rodízio justo ({contexto.ContagemEscalacoes(musicoId.Value)} domingo(s) no período; {rest}).";
    }

    private static int SemanasEntre(DateOnly from, DateOnly to) =>
        Math.Max(0, (int)Math.Round((to.DayNumber - from.DayNumber) / 7.0));
}
