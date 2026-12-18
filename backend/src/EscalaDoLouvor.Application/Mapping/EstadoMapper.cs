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
    public static string FormatarData(DateOnly data) => data.ToString("yyyy-MM-dd");

    public static HinoDto ToDto(Hino hino, IReadOnlyDictionary<int, UsoHino> uso)
    {
        var hymnUsage = uso.GetValueOrDefault(hino.Id, UsoHino.Empty);
        return new HinoDto(
            hino.Id,
            hino.Titulo,
            hino.TomMusical,
            hino.TomReferencia,
            hino.Letra,
            hino.PalavrasChave.ToList(),
            hymnUsage.VezesUsado,
            hymnUsage.UltimaDataUso is { } last ? FormatarData(last) : null);
    }

    public static MusicoDto ToDto(
        Musico musico,
        IReadOnlyDictionary<int, UsoMusico> uso)
    {
        var musicianUsage = uso.GetValueOrDefault(musico.Id, UsoMusico.Empty);
        return new MusicoDto(
            musico.Id,
            musico.Name,
            musico.Instrumentos.Select(Instrumentos.ParaNome).ToList(),
            musicianUsage.VezesEscalado,
            musicianUsage.UltimaDataEscalado is { } last ? FormatarData(last) : null);
    }

    public static EscalaDomingoDto ToDto(EscalaDomingo escala)
    {
        var alocacoes = new Dictionary<string, int>();
        foreach (var instrumento in Instrumentos.Todos)
        {
            if (escala.MusicoPara(instrumento) is { } musicoId)
            {
                alocacoes[Instrumentos.ParaNome(instrumento)] = musicoId;
            }
        }

        return new EscalaDomingoDto(
            FormatarData(escala.Date),
            escala.PalavraDoLider,
            escala.HinosIds.ToList(),
            alocacoes,
            escala.EstaConfirmada ? "confirmed" : "draft");
    }

    public static RespostaVoluntarioDto ToDto(RespostaVoluntario resposta) => new(
        FormatarData(resposta.Date),
        resposta.MusicoId,
        Instrumentos.ParaNome(resposta.Instrumento),
        resposta.Status == StatusResposta.Can ? "can" : "cannot");

    public static ProblemaDto ToDto(Problema problema) => new(
        problema.Kind,
        problema.Date is { } data ? FormatarData(data) : null,
        problema.Titulo,
        problema.Detalhe,
        problema.Correcao is null
            ? null
            : new CorrecaoProblemaDto(
                problema.Correcao.Kind,
                FormatarData(problema.Correcao.Date),
                problema.Correcao.Instrumento is { } instrumento
                    ? Instrumentos.ParaNome(instrumento)
                    : null,
                problema.Correcao.MusicoId,
                problema.Correcao.Rotulo));

    public static EstadoAppDto ParaEstadoApp(
        IReadOnlyList<Hino> hinos,
        IReadOnlyList<Musico> musicos,
        IReadOnlyList<EscalaDomingo> escalas,
        IReadOnlyList<RespostaVoluntario> respostas)
    {
        var hymnUsage = UsoEscala.UsoHinosDe(escalas);
        var musicianUsage = UsoEscala.UsoMusicosDe(escalas);

        var indisponiveis = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var musico in musicos)
        {
            var datas = musico.Indisponibilidades
                .Select(item => item.Date)
                .OrderBy(data => data)
                .Select(FormatarData)
                .ToList();

            if (datas.Count > 0)
            {
                indisponiveis[musico.Id.ToString()] = datas;
            }
        }

        return new EstadoAppDto(
            hinos.Select(hino => ToDto(hino, hymnUsage)).ToList(),
            musicos.Select(musico => ToDto(musico, musicianUsage)).ToList(),
            escalas.OrderBy(escala => escala.Date).Select(ToDto).ToList(),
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
        DateOnly hoje) =>
        new(hinos, musicos, escalas, MapaIndisponibilidades(musicos), respostas, hoje);
}
