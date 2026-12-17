namespace EscalaDoLouvor.Domain;

/// <summary>
/// Fotografia dos dados que o assistente consulta: repertório, equipe,
/// escalas, indisponibilidades, respostas e a data de hoje (injetada para
/// os testes serem determinísticos).
/// </summary>
public sealed record ContextoAssistente(
    IReadOnlyList<Hino> Hinos,
    IReadOnlyList<Musico> Musicos,
    IReadOnlyList<EscalaDomingo> Escalas,
    IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> Indisponiveis,
    IReadOnlyList<RespostaVoluntario> Respostas,
    DateOnly Today)
{
    public Hino? HinoPorId(int id) => Hinos.FirstOrDefault(hino => hino.Id == id);

    public Musico? MusicoPorId(int id) =>
        Musicos.FirstOrDefault(musico => musico.Id == id);

    public EscalaDomingo? EscalaPorData(DateOnly date) =>
        Escalas.FirstOrDefault(plan => plan.Date == date);

    public IReadOnlyList<EscalaDomingo> EscalasOrdenadas() =>
        Escalas.OrderBy(plan => plan.Date).ToList();

    /// <summary>Quantos domingos a pessoa aparece nas escalas do contexto.</summary>
    public int ContagemEscalacoes(int musicoId) => Escalas.Count(
        plan => plan.AlocacoesPorInstrumento().Values.Contains(musicoId));

    /// <summary>Quantas vezes o hino aparece nas escalas do contexto.</summary>
    public int ContagemHino(int hinoId) => Escalas.Count(plan => plan.HinosIds.Contains(hinoId));

    /// <summary>Datas em que a pessoa respondeu "Não posso".</summary>
    public IReadOnlySet<DateOnly> DatasRecusadas(int musicoId) => Respostas
        .Where(response =>
            response.MusicoId == musicoId && response.Status == StatusResposta.Cannot)
        .Select(response => response.Date)
        .ToHashSet();

    public bool EstaIndisponivel(int musicoId, DateOnly date) =>
        Indisponiveis.TryGetValue(musicoId, out var dates) && dates.Contains(date);
}
