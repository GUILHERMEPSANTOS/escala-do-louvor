using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Entradas da geração de escalas. Os usos iniciais representam o
/// histórico fora do período gerado; os domingos confirmados dentro do
/// período são registrados pelo próprio gerador.
/// </summary>
public sealed record EntradaGeracaoEscala(
    IReadOnlyList<Hino> Hinos,
    IReadOnlyList<Musico> Musicos,
    IReadOnlyList<EscalaDomingo> ExistingPlans,
    IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> Indisponiveis,
    IReadOnlyDictionary<int, UsoHino> InitialHymnUsage,
    IReadOnlyDictionary<int, UsoMusico> InitialMusicianUsage);

/// <summary>
/// Geração de escalas: escolha dos 2 hinos (palavra do líder + equilíbrio
/// de uso + complementaridade) e rodízio justo da equipe. Porte fiel do
/// algoritmo original, incluindo a ordem dos critérios de desempate e a
/// preservação de domingos confirmados.
/// </summary>
public static class GeradorEscala
{
    /// <summary>
    /// Gera as escalas dos domingos pedidos. Domingos confirmados são
    /// preservados exatamente como estão; só os rascunhos são remontados.
    /// </summary>
    public static Result<IReadOnlyList<EscalaDomingo>> Gerar(
        EntradaGeracaoEscala entrada,
        IReadOnlyList<DateOnly> domingos,
        string palavraDoLider)
    {
        var existingByDate = entrada.ExistingPlans.ToDictionary(escala => escala.Date);
        var hymnUsage = entrada.Hinos.ToDictionary(
            hino => hino.Id,
            hino => entrada.InitialHymnUsage.GetValueOrDefault(hino.Id, UsoHino.Empty));
        var musicianUsage = entrada.Musicos.ToDictionary(
            musico => musico.Id,
            musico => entrada.InitialMusicianUsage.GetValueOrDefault(
                musico.Id, UsoMusico.Empty));

        var escalas = new List<EscalaDomingo>();
        foreach (var data in domingos.OrderBy(domingo => domingo))
        {
            if (existingByDate.TryGetValue(data, out var existente) && existente.EstaConfirmada)
            {
                escalas.Add(existente);
                RegistrarUso(existente, hymnUsage, musicianUsage);
                continue;
            }

            var escolhidos = EscolherHinos(entrada.Hinos, hymnUsage, palavraDoLider);
            if (escolhidos.IsFailure)
            {
                return Result.Failure<IReadOnlyList<EscalaDomingo>>(escolhidos.Error!);
            }

            var created = EscalaDomingo.CriarRascunho(
                data,
                palavraDoLider,
                escolhidos.Value,
                MontarEquipe(entrada.Musicos, musicianUsage, data, entrada.Indisponiveis));
            if (created.IsFailure)
            {
                return Result.Failure<IReadOnlyList<EscalaDomingo>>(created.Error!);
            }

            escalas.Add(created.Value);
            RegistrarUso(created.Value, hymnUsage, musicianUsage);
        }

        return Result.Success<IReadOnlyList<EscalaDomingo>>(escalas);
    }

    /// <summary>
    /// Escolhe 2 hinos para um domingo. A pontuação combina o casamento com
    /// a palavra do líder, o equilíbrio de uso no período e, no segundo
    /// hino, a complementaridade temática com o primeiro.
    /// </summary>
    public static Result<IReadOnlyList<int>> EscolherHinos(
        IReadOnlyList<Hino> hinos,
        IReadOnlyDictionary<int, UsoHino> uso,
        string palavraDoLider)
    {
        if (hinos.Count < 2)
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "hinos.min_repertoire",
                "São necessários pelo menos 2 hinos no repertório."));
        }

        UsoHino UsageOf(Hino hino) => uso.GetValueOrDefault(hino.Id, UsoHino.Empty);
        int ScoreOf(Hino hino) => CombinadorPalavraDoLider.Pontuar(hino, palavraDoLider);
        int PointsOf(Hino hino) => ScoreOf(hino) - UsageOf(hino).VezesUsado;
        string LastUsedKey(Hino hino) =>
            UsageOf(hino).UltimaDataUso?.ToString("yyyy-MM-dd") ?? string.Empty;

        // OrderBy é estável, como o sort do JavaScript: empates totais
        // mantêm a ordem original do repertório.
        var ranked = hinos
            .OrderByDescending(PointsOf)
            .ThenByDescending(ScoreOf)
            .ThenBy(LastUsedKey, StringComparer.Ordinal)
            .ToList();
        var first = ranked[0];

        var firstKeywords = first.PalavrasChave
            .Select(NormalizadorTexto.Normalizar)
            .ToHashSet(StringComparer.Ordinal);
        int SharedKeywords(Hino hino) => hino.PalavrasChave.Count(
            keyword => firstKeywords.Contains(NormalizadorTexto.Normalizar(keyword)));

        var second = ranked
            .Skip(1)
            .OrderByDescending(PointsOf)
            .ThenByDescending(SharedKeywords)
            .ThenByDescending(ScoreOf)
            .ThenBy(LastUsedKey, StringComparer.Ordinal)
            .First();

        return Result.Success<IReadOnlyList<int>>([first.Id, second.Id]);
    }

    /// <summary>
    /// Monta a equipe de um domingo em rodízio: quando há mais de uma
    /// pessoa para a função, escolhe quem foi escalado menos vezes (e há
    /// mais tempo). Ninguém ocupa duas funções e indisponíveis ficam fora.
    /// </summary>
    public static IReadOnlyDictionary<Instrumento, int> MontarEquipe(
        IReadOnlyList<Musico> musicos,
        IReadOnlyDictionary<int, UsoMusico> uso,
        DateOnly data,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> indisponiveis)
    {
        var alocacoes = new Dictionary<Instrumento, int>();
        var alreadyAssigned = new HashSet<int>();

        foreach (var instrumento in Instrumentos.Todos)
        {
            var chosen = musicos
                .Where(musico =>
                    musico.Toca(instrumento)
                    && !alreadyAssigned.Contains(musico.Id)
                    && !(indisponiveis.TryGetValue(musico.Id, out var datas)
                        && datas.Contains(data)))
                .OrderBy(musico =>
                    uso.GetValueOrDefault(musico.Id, UsoMusico.Empty).VezesEscalado)
                .ThenBy(
                    musico => uso.GetValueOrDefault(musico.Id, UsoMusico.Empty)
                        .UltimaDataEscalado?.ToString("yyyy-MM-dd") ?? string.Empty,
                    StringComparer.Ordinal)
                .FirstOrDefault();

            if (chosen is not null)
            {
                alocacoes[instrumento] = chosen.Id;
                alreadyAssigned.Add(chosen.Id);
            }
        }

        return alocacoes;
    }

    private static void RegistrarUso(
        EscalaDomingo escala,
        Dictionary<int, UsoHino> hymnUsage,
        Dictionary<int, UsoMusico> musicianUsage)
    {
        foreach (var hinoId in escala.HinosIds)
        {
            var atual = hymnUsage.GetValueOrDefault(hinoId, UsoHino.Empty);
            hymnUsage[hinoId] = new UsoHino(atual.VezesUsado + 1, escala.Date);
        }

        foreach (var musicoId in escala.AlocacoesPorInstrumento().Values)
        {
            var atual = musicianUsage.GetValueOrDefault(musicoId, UsoMusico.Empty);
            musicianUsage[musicoId] =
                new UsoMusico(atual.VezesEscalado + 1, escala.Date);
        }
    }
}
