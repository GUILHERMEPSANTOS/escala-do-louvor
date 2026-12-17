namespace EscalaDoLouvor.Domain;

/// <summary>Tipos de problema detectados pelo assistente (mesmos códigos do cliente).</summary>
public static class TiposProblema
{
    public const string UnavailableScheduled = "indisponiveis-scheduled";
    public const string DeclinedScheduled = "declined-scheduled";
    public const string DoubleInstrument = "double-instrumento";
    public const string EmptyInstrument = "empty-instrumento";
    public const string HymnMissingKey = "hino-missing-key";
    public const string HymnRepeated = "hino-repeated";
    public const string MusicianOverloaded = "musico-overloaded";
    public const string UnconfirmedSoon = "unconfirmed-soon";
}

/// <summary>Conserto em um toque oferecido junto de um problema.</summary>
public sealed record CorrecaoProblema(
    string Kind,
    DateOnly Date,
    Instrumento? Instrumento,
    int? MusicoId,
    string Rotulo)
{
    public const string SubstituteKind = "substitute";
    public const string ConfirmPlanKind = "confirm-plan";
}

/// <summary>Problema encontrado na escala, com explicação e conserto quando há.</summary>
public sealed record Problema(
    string Kind,
    DateOnly? Date,
    string Titulo,
    string Detalhe,
    CorrecaoProblema? Correcao);

/// <summary>
/// Detecta problemas da escala e, quando dá, oferece o conserto em um
/// toque. Nada é alterado aqui: a decisão continua sendo da pessoa.
/// </summary>
public static class DetectorProblemas
{
    public static IReadOnlyList<Problema> Detect(ContextoAssistente contexto)
    {
        var problemas = new List<Problema>();
        var escalas = contexto.EscalasOrdenadas();

        foreach (var plan in escalas)
        {
            DetectarProblemasEscala(contexto, plan, problemas);
        }

        DetectarTonsFaltantes(contexto, problemas);
        DetectarHinosRepetidos(contexto, escalas, problemas);
        DetectarSobrecarga(contexto, escalas, problemas);
        return problemas;
    }

    private static void DetectarProblemasEscala(
        ContextoAssistente contexto,
        EscalaDomingo plan,
        List<Problema> problemas)
    {
        var dateText = FormatarData(plan.Date);
        var seen = new Dictionary<int, Instrumento>();

        foreach (var instrumento in Instrumentos.All)
        {
            var musicoId = plan.MusicoPara(instrumento);
            if (musicoId is null)
            {
                var hasCandidate = contexto.Musicos.Any(
                    musico => musico.Toca(instrumento));
                if (hasCandidate)
                {
                    problemas.Add(new Problema(
                        TiposProblema.EmptyInstrument,
                        plan.Date,
                        $"{Instrumentos.ParaNome(instrumento)} sem ninguém em {dateText}",
                        $"O domingo {dateText} está sem {Instrumentos.ParaNome(instrumento).ToLowerInvariant()}.",
                        CorrecaoSubstituto(contexto, plan.Date, instrumento)));
                }

                continue;
            }

            var name = contexto.MusicoPorId(musicoId.Value)?.Name ?? "Alguém";

            if (seen.TryGetValue(musicoId.Value, out var previousInstrument))
            {
                problemas.Add(new Problema(
                    TiposProblema.DoubleInstrument,
                    plan.Date,
                    $"{name} em duas funções em {dateText}",
                    $"{name} está em {Instrumentos.ParaNome(previousInstrument)} e {Instrumentos.ParaNome(instrumento)} no mesmo domingo.",
                    CorrecaoSubstituto(contexto, plan.Date, instrumento)));
            }

            seen[musicoId.Value] = instrumento;

            if (contexto.EstaIndisponivel(musicoId.Value, plan.Date))
            {
                problemas.Add(new Problema(
                    TiposProblema.UnavailableScheduled,
                    plan.Date,
                    $"{name} está indisponível em {dateText}",
                    $"{name} marcou que não pode em {dateText}, mas está escalado em {Instrumentos.ParaNome(instrumento)}.",
                    CorrecaoSubstituto(contexto, plan.Date, instrumento)));
            }

            if (contexto.DatasRecusadas(musicoId.Value).Contains(plan.Date))
            {
                problemas.Add(new Problema(
                    TiposProblema.DeclinedScheduled,
                    plan.Date,
                    $"{name} avisou que não pode em {dateText}",
                    $"{name} respondeu \"Não posso\" para {Instrumentos.ParaNome(instrumento)} em {dateText}.",
                    CorrecaoSubstituto(contexto, plan.Date, instrumento)));
            }
        }

        if (plan.Status == StatusEscala.Draft && plan.Date >= contexto.Today)
        {
            var days = plan.Date.DayNumber - contexto.Today.DayNumber;
            if (days <= 7)
            {
                problemas.Add(new Problema(
                    TiposProblema.UnconfirmedSoon,
                    plan.Date,
                    $"Domingo {dateText} ainda é rascunho",
                    "Falta menos de uma semana e a escala ainda não foi confirmada. A equipe ainda não foi avisada.",
                    new CorrecaoProblema(
                        CorrecaoProblema.ConfirmPlanKind,
                        plan.Date,
                        null,
                        null,
                        "Confirmar este domingo")));
            }
        }
    }

    private static void DetectarTonsFaltantes(ContextoAssistente contexto, List<Problema> problemas)
    {
        foreach (var hino in contexto.Hinos)
        {
            if (hino.TomMusical == string.Empty && contexto.ContagemHino(hino.Id) > 0)
            {
                problemas.Add(new Problema(
                    TiposProblema.HymnMissingKey,
                    null,
                    $"\"{hino.Titulo}\" está sem tom definido",
                    $"O hino \"{hino.Titulo}\" já está em escalas, mas o tom da equipe ainda não foi definido.",
                    null));
            }
        }
    }

    private static void DetectarHinosRepetidos(
        ContextoAssistente contexto,
        IReadOnlyList<EscalaDomingo> escalas,
        List<Problema> problemas)
    {
        for (var i = 1; i < escalas.Count; i++)
        {
            var previous = escalas[i - 1];
            var current = escalas[i];
            foreach (var hinoId in current.HinosIds)
            {
                if (!previous.HinosIds.Contains(hinoId))
                {
                    continue;
                }

                var hino = contexto.HinoPorId(hinoId);
                problemas.Add(new Problema(
                    TiposProblema.HymnRepeated,
                    current.Date,
                    $"\"{hino?.Titulo ?? "Hino"}\" repetido em domingos seguidos",
                    $"\"{hino?.Titulo ?? "O hino"}\" tocou em {FormatarData(previous.Date)} e de novo em {FormatarData(current.Date)}.",
                    null));
            }
        }
    }

    private static void DetectarSobrecarga(
        ContextoAssistente contexto,
        IReadOnlyList<EscalaDomingo> escalas,
        List<Problema> problemas)
    {
        foreach (var musico in contexto.Musicos)
        {
            var streak = 0;
            var maxStreak = 0;
            foreach (var plan in escalas)
            {
                if (plan.AlocacoesPorInstrumento().Values.Contains(musico.Id))
                {
                    streak++;
                    maxStreak = Math.Max(maxStreak, streak);
                }
                else
                {
                    streak = 0;
                }
            }

            if (maxStreak >= 4)
            {
                problemas.Add(new Problema(
                    TiposProblema.MusicianOverloaded,
                    null,
                    $"{musico.Name} está sobrecarregado",
                    $"{musico.Name} está escalado em {maxStreak} domingos seguidos ({contexto.ContagemEscalacoes(musico.Id)} no período). Vale dar um descanso.",
                    null));
            }
        }
    }

    private static CorrecaoProblema? CorrecaoSubstituto(
        ContextoAssistente contexto,
        DateOnly date,
        Instrumento instrumento)
    {
        var substitute = SugestorSubstituto.Suggest(contexto, date, instrumento);
        return substitute is null
            ? null
            : new CorrecaoProblema(
                CorrecaoProblema.SubstituteKind,
                date,
                instrumento,
                substitute.Id,
                $"Trocar por {substitute.Name}");
    }

    internal static string FormatarData(DateOnly date) => date.ToString("yyyy-MM-dd");
}
