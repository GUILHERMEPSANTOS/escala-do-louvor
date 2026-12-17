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

    public EscalaDomingo? EscalaPorData(DateOnly data) =>
        Escalas.FirstOrDefault(escala => escala.Date == data);

    public IReadOnlyList<EscalaDomingo> EscalasOrdenadas() =>
        Escalas.OrderBy(escala => escala.Date).ToList();

    /// <summary>Quantos domingos a pessoa aparece nas escalas do contexto.</summary>
    public int ContagemEscalacoes(int musicoId) => Escalas.Count(
        escala => escala.AlocacoesPorInstrumento().Values.Contains(musicoId));

    /// <summary>Quantas vezes o hino aparece nas escalas do contexto.</summary>
    public int ContagemHino(int hinoId) => Escalas.Count(escala => escala.HinosIds.Contains(hinoId));

    /// <summary>Datas em que a pessoa respondeu "Não posso".</summary>
    public IReadOnlySet<DateOnly> DatasRecusadas(int musicoId) => Respostas
        .Where(resposta =>
            resposta.MusicoId == musicoId && resposta.Status == StatusResposta.Cannot)
        .Select(resposta => resposta.Date)
        .ToHashSet();

    public bool EstaIndisponivel(int musicoId, DateOnly data) =>
        Indisponiveis.TryGetValue(musicoId, out var datas) && datas.Contains(data);
}
