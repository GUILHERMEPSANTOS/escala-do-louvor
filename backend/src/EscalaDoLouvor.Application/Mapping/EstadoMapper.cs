using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.Application.Mapping;

/// <summary>
/// Traduz entidades do domínio para os DTOs do contrato HTTP e monta o
/// contexto do assistente. Os contadores exibidos são derivados das
/// escalas aqui, no momento da leitura.
/// </summary>
public static class EstadoMapper
{
    public static string FormatarData(DateOnly date) => date.ToString("yyyy-MM-dd");

    public static HymnDto ToDto(Hino hino, IReadOnlyDictionary<int, UsoHino> uso)
    {
        var hymnUsage = uso.GetValueOrDefault(hino.Id, UsoHino.Empty);
        return new HymnDto(
            hino.Id,
            hino.Titulo,
            hino.TomMusical,
            hino.TomReferencia,
            hino.Letra,
            hino.PalavrasChave.ToList(),
            hymnUsage.VezesUsado,
            hymnUsage.UltimaDataUso is { } last ? FormatarData(last) : null);
    }

    public static MusicianDto ToDto(
        Musico musico,
        IReadOnlyDictionary<int, UsoMusico> uso)
    {
        var musicianUsage = uso.GetValueOrDefault(musico.Id, UsoMusico.Empty);
        return new MusicianDto(
            musico.Id,
            musico.Name,
            musico.Instrumentos.Select(Instrumentos.ParaNome).ToList(),
            musicianUsage.VezesEscalado,
            musicianUsage.UltimaDataEscalado is { } last ? FormatarData(last) : null);
    }

    public static SundayPlanDto ToDto(EscalaDomingo plan)
    {
        var alocacoes = new Dictionary<string, int>();
        foreach (var instrumento in Instrumentos.All)
        {
            if (plan.MusicoPara(instrumento) is { } musicoId)
            {
                alocacoes[Instrumentos.ParaNome(instrumento)] = musicoId;
            }
        }

        return new SundayPlanDto(
            FormatarData(plan.Date),
            plan.PalavraDoLider,
            plan.HinosIds.ToList(),
            alocacoes,
            plan.EstaConfirmada ? "confirmed" : "draft");
    }

    public static VolunteerResponseDto ToDto(RespostaVoluntario response) => new(
        FormatarData(response.Date),
        response.MusicoId,
        Instrumentos.ParaNome(response.Instrumento),
        response.Status == StatusResposta.Can ? "can" : "cannot");

    public static ProblemDto ToDto(Problema problema) => new(
        problema.Kind,
        problema.Date is { } date ? FormatarData(date) : null,
        problema.Titulo,
        problema.Detalhe,
        problema.Correcao is null
            ? null
            : new ProblemFixDto(
                problema.Correcao.Kind,
                FormatarData(problema.Correcao.Date),
                problema.Correcao.Instrumento is { } instrumento
                    ? Instrumentos.ParaNome(instrumento)
                    : null,
                problema.Correcao.MusicoId,
                problema.Correcao.Rotulo));

    public static AppStateDto ParaEstadoApp(
        IReadOnlyList<Hino> hinos,
        IReadOnlyList<Musico> musicos,
        IReadOnlyList<EscalaDomingo> escalas,
        IReadOnlyList<RespostaVoluntario> respostas)
    {
        var hymnUsage = UsoEscala.HymnUsageFrom(escalas);
        var musicianUsage = UsoEscala.MusicianUsageFrom(escalas);

        var indisponiveis = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var musico in musicos)
        {
            var dates = musico.Indisponibilidades
                .Select(item => item.Date)
                .OrderBy(date => date)
                .Select(FormatarData)
                .ToList();
            if (dates.Count > 0)
            {
                indisponiveis[musico.Id.ToString()] = dates;
            }
        }

        return new AppStateDto(
            hinos.Select(hino => ToDto(hino, hymnUsage)).ToList(),
            musicos.Select(musico => ToDto(musico, musicianUsage)).ToList(),
            escalas.OrderBy(plan => plan.Date).Select(ToDto).ToList(),
            indisponiveis,
            respostas.Select(ToDto).ToList());
    }

    public static IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> MapaIndisponibilidades(
        IReadOnlyList<Musico> musicos) =>
        musicos.ToDictionary(
            musico => musico.Id,
            musico => (IReadOnlySet<DateOnly>)musico.Indisponibilidades
                .Select(item => item.Date)
                .ToHashSet());

    public static ContextoAssistente ParaContextoAssistente(
        IReadOnlyList<Hino> hinos,
        IReadOnlyList<Musico> musicos,
        IReadOnlyList<EscalaDomingo> escalas,
        IReadOnlyList<RespostaVoluntario> respostas,
        DateOnly today) =>
        new(hinos, musicos, escalas, MapaIndisponibilidades(musicos), respostas, today);
}
