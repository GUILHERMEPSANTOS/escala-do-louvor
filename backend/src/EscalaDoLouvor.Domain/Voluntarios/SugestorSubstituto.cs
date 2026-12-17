namespace EscalaDoLouvor.Domain;

/// <summary>Sugestão de substituto para uma função em um domingo.</summary>
public static class SugestorSubstituto
{
    /// <summary>
    /// Sugere quem pode substituir uma função num domingo: toca a função,
    /// não está escalado em outra função no dia, não está indisponível nem
    /// recusou, e é quem foi escalado menos vezes (rodízio justo).
    /// </summary>
    public static Musico? Suggest(ContextoAssistente contexto, DateOnly date, Instrumento instrumento)
    {
        var plan = contexto.EscalaPorData(date);
        var assigned = plan is null
            ? new HashSet<int>()
            : plan.AlocacoesPorInstrumento().Values.ToHashSet();

        return contexto.Musicos
            .Where(musico =>
                musico.Toca(instrumento)
                && !assigned.Contains(musico.Id)
                && !contexto.EstaIndisponivel(musico.Id, date)
                && !contexto.DatasRecusadas(musico.Id).Contains(date))
            .OrderBy(musico => contexto.ContagemEscalacoes(musico.Id))
            .FirstOrDefault();
    }
}
