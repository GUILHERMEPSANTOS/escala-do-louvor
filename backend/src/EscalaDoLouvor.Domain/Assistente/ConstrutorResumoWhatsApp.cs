namespace EscalaDoLouvor.Domain;

/// <summary>Resumo da escala pronto para enviar à equipe no WhatsApp.</summary>
public static class ConstrutorResumoWhatsApp
{
    public static string Construir(ContextoAssistente contexto, DateOnly data)
    {
        var escala = contexto.EscalaPorData(data);
        if (escala is null)
        {
            return "Este domingo ainda não foi montado.";
        }

        var linhasHinos = escala.HinosIds.Select((id, indice) =>
        {
            var hino = contexto.HinoPorId(id);
            var tom = hino is not null && hino.TomMusical != string.Empty
                ? $"tom {hino.TomMusical}"
                : "tom a definir";
            return $"{indice + 1}. {hino?.Titulo ?? "Hino"} — {tom}";
        });

        var linhasEquipe = Instrumentos.Todos.Select(instrumento =>
        {
            var id = escala.MusicoPara(instrumento);
            var nome = id is null
                ? "—"
                : contexto.MusicoPorId(id.Value)?.Name ?? "—";
            return $"- {Instrumentos.ParaNome(instrumento)}: {nome}";
        });

        var linhas = new List<string>
        {
            $"Pessoal, a escala deste domingo ({DetectorProblemas.FormatarData(escala.Date)}) está {(escala.EstaConfirmada ? "confirmada" : "em rascunho")}:",
            string.Empty,
            "Hinos e tons",
        };
        linhas.AddRange(linhasHinos);
        linhas.Add(string.Empty);
        linhas.Add("Equipe");
        linhas.AddRange(linhasEquipe);
        linhas.Add(string.Empty);
        linhas.Add("Se alguém não puder tocar/cantar neste domingo, me avisa para eu ajustar a escala. Obrigado!");
        return string.Join("\n", linhas);
    }
}
