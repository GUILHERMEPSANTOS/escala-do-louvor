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
    public static Result<IReadOnlyList<EscalaDomingo>> Generate(
        EntradaGeracaoEscala input,
        IReadOnlyList<DateOnly> sundays,
        string palavraDoLider)
    {
        var existingByDate = input.ExistingPlans.ToDictionary(plan => plan.Date);
        var hymnUsage = input.Hinos.ToDictionary(
            hino => hino.Id,
            hino => input.InitialHymnUsage.GetValueOrDefault(hino.Id, UsoHino.Empty));
        var musicianUsage = input.Musicos.ToDictionary(
            musico => musico.Id,
            musico => input.InitialMusicianUsage.GetValueOrDefault(
                musico.Id, UsoMusico.Empty));

        var escalas = new List<EscalaDomingo>();
        foreach (var date in sundays.OrderBy(sunday => sunday))
        {
            if (existingByDate.TryGetValue(date, out var existing) && existing.EstaConfirmada)
            {
                escalas.Add(existing);
                RegisterUsage(existing, hymnUsage, musicianUsage);
                continue;
            }

            var picked = PickHymns(input.Hinos, hymnUsage, palavraDoLider);
            if (picked.IsFailure)
            {
                return Result.Failure<IReadOnlyList<EscalaDomingo>>(picked.Error!);
            }

            var created = EscalaDomingo.CriarRascunho(
                date,
                palavraDoLider,
                picked.Value,
                BuildTeam(input.Musicos, musicianUsage, date, input.Indisponiveis));
            if (created.IsFailure)
            {
                return Result.Failure<IReadOnlyList<EscalaDomingo>>(created.Error!);
            }

            escalas.Add(created.Value);
            RegisterUsage(created.Value, hymnUsage, musicianUsage);
        }

        return Result.Success<IReadOnlyList<EscalaDomingo>>(escalas);
    }

    /// <summary>
    /// Escolhe 2 hinos para um domingo. A pontuação combina o casamento com
    /// a palavra do líder, o equilíbrio de uso no período e, no segundo
    /// hino, a complementaridade temática com o primeiro.
    /// </summary>
    public static Result<IReadOnlyList<int>> PickHymns(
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
        int ScoreOf(Hino hino) => CombinadorPalavraDoLider.Score(hino, palavraDoLider);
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
            .Select(NormalizadorTexto.Normalize)
            .ToHashSet(StringComparer.Ordinal);
        int SharedKeywords(Hino hino) => hino.PalavrasChave.Count(
            keyword => firstKeywords.Contains(NormalizadorTexto.Normalize(keyword)));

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
    public static IReadOnlyDictionary<Instrumento, int> BuildTeam(
        IReadOnlyList<Musico> musicos,
        IReadOnlyDictionary<int, UsoMusico> uso,
        DateOnly date,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> indisponiveis)
    {
        var alocacoes = new Dictionary<Instrumento, int>();
        var alreadyAssigned = new HashSet<int>();

        foreach (var instrumento in Instrumentos.All)
        {
            var chosen = musicos
                .Where(musico =>
                    musico.Toca(instrumento)
                    && !alreadyAssigned.Contains(musico.Id)
                    && !(indisponiveis.TryGetValue(musico.Id, out var dates)
                        && dates.Contains(date)))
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

    private static void RegisterUsage(
        EscalaDomingo plan,
        Dictionary<int, UsoHino> hymnUsage,
        Dictionary<int, UsoMusico> musicianUsage)
    {
        foreach (var hinoId in plan.HinosIds)
        {
            var current = hymnUsage.GetValueOrDefault(hinoId, UsoHino.Empty);
            hymnUsage[hinoId] = new UsoHino(current.VezesUsado + 1, plan.Date);
        }

        foreach (var musicoId in plan.AlocacoesPorInstrumento().Values)
        {
            var current = musicianUsage.GetValueOrDefault(musicoId, UsoMusico.Empty);
            musicianUsage[musicoId] =
                new UsoMusico(current.VezesEscalado + 1, plan.Date);
        }
    }
}
