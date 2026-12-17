namespace EscalaDoLouvor.Domain;

/// <summary>Resumo da escala pronto para enviar à equipe no WhatsApp.</summary>
public static class ConstrutorResumoWhatsApp
{
    public static string Build(ContextoAssistente contexto, DateOnly date)
    {
        var plan = contexto.EscalaPorData(date);
        if (plan is null)
        {
            return "Este domingo ainda não foi montado.";
        }

        var hymnLines = plan.HinosIds.Select((id, index) =>
        {
            var hino = contexto.HinoPorId(id);
            var key = hino is not null && hino.TomMusical != string.Empty
                ? $"tom {hino.TomMusical}"
                : "tom a definir";
            return $"{index + 1}. {hino?.Titulo ?? "Hino"} — {key}";
        });

        var teamLines = Instrumentos.All.Select(instrumento =>
        {
            var id = plan.MusicoPara(instrumento);
            var name = id is null
                ? "—"
                : contexto.MusicoPorId(id.Value)?.Name ?? "—";
            return $"- {Instrumentos.ParaNome(instrumento)}: {name}";
        });

        var lines = new List<string>
        {
            $"Pessoal, a escala deste domingo ({DetectorProblemas.FormatarData(plan.Date)}) está {(plan.EstaConfirmada ? "confirmada" : "em rascunho")}:",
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
