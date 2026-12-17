namespace EscalaDoLouvor.Domain;

/// <summary>Tipos de problema detectados pelo assistente (mesmos códigos do cliente).</summary>
public static class TiposProblema
{
    public const string IndisponivelEscalado = "indisponiveis-scheduled";
    public const string RecusaEscalado = "declined-scheduled";
    public const string InstrumentoDuplo = "double-instrumento";
    public const string InstrumentoVazio = "empty-instrumento";
    public const string HinoSemTom = "hino-missing-key";
    public const string HinoRepetido = "hino-repeated";
    public const string MusicoSobrecarregado = "musico-overloaded";
    public const string ProximoSemConfirmar = "unconfirmed-soon";
}

/// <summary>Conserto em um toque oferecido junto de um problema.</summary>
public sealed record CorrecaoProblema(
    string Kind,
    DateOnly Date,
    Instrumento? Instrumento,
    int? MusicoId,
    string Rotulo)
{
    public const string TipoSubstituto = "substitute";
    public const string TipoConfirmarEscala = "confirm-escala";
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
    public static IReadOnlyList<Problema> Detectar(ContextoAssistente contexto)
    {
        var problemas = new List<Problema>();
        var escalas = contexto.EscalasOrdenadas();

        foreach (var escala in escalas)
        {
            DetectarProblemasEscala(contexto, escala, problemas);
        }

        DetectarTonsFaltantes(contexto, problemas);
        DetectarHinosRepetidos(contexto, escalas, problemas);
        DetectarSobrecarga(contexto, escalas, problemas);
        return problemas;
    }

    private static void DetectarProblemasEscala(
        ContextoAssistente contexto,
        EscalaDomingo escala,
        List<Problema> problemas)
    {
        var dateText = FormatarData(escala.Date);
        var seen = new Dictionary<int, Instrumento>();

        foreach (var instrumento in Instrumentos.Todos)
        {
            var musicoId = escala.MusicoPara(instrumento);
            if (musicoId is null)
            {
                var hasCandidate = contexto.Musicos.Any(
                    musico => musico.Toca(instrumento));
                if (hasCandidate)
                {
                    problemas.Add(new Problema(
                        TiposProblema.InstrumentoVazio,
                        escala.Date,
                        $"{Instrumentos.ParaNome(instrumento)} sem ninguém em {dateText}",
                        $"O domingo {dateText} está sem {Instrumentos.ParaNome(instrumento).ToLowerInvariant()}.",
                        CorrecaoSubstituto(contexto, escala.Date, instrumento)));
                }

                continue;
            }

            var nome = contexto.MusicoPorId(musicoId.Value)?.Name ?? "Alguém";

            if (seen.TryGetValue(musicoId.Value, out var previousInstrument))
            {
                problemas.Add(new Problema(
                    TiposProblema.InstrumentoDuplo,
                    escala.Date,
                    $"{nome} em duas funções em {dateText}",
                    $"{nome} está em {Instrumentos.ParaNome(previousInstrument)} e {Instrumentos.ParaNome(instrumento)} no mesmo domingo.",
                    CorrecaoSubstituto(contexto, escala.Date, instrumento)));
            }

            seen[musicoId.Value] = instrumento;

            if (contexto.EstaIndisponivel(musicoId.Value, escala.Date))
            {
                problemas.Add(new Problema(
                    TiposProblema.IndisponivelEscalado,
                    escala.Date,
                    $"{nome} está indisponível em {dateText}",
                    $"{nome} marcou que não pode em {dateText}, mas está escalado em {Instrumentos.ParaNome(instrumento)}.",
                    CorrecaoSubstituto(contexto, escala.Date, instrumento)));
            }

            if (contexto.DatasRecusadas(musicoId.Value).Contains(escala.Date))
            {
                problemas.Add(new Problema(
                    TiposProblema.RecusaEscalado,
                    escala.Date,
                    $"{nome} avisou que não pode em {dateText}",
                    $"{nome} respondeu \"Não posso\" para {Instrumentos.ParaNome(instrumento)} em {dateText}.",
                    CorrecaoSubstituto(contexto, escala.Date, instrumento)));
            }
        }

        if (escala.Status == StatusEscala.Draft && escala.Date >= contexto.Today)
        {
            var days = escala.Date.DayNumber - contexto.Today.DayNumber;
            if (days <= 7)
            {
                problemas.Add(new Problema(
                    TiposProblema.ProximoSemConfirmar,
                    escala.Date,
                    $"Domingo {dateText} ainda é rascunho",
                    "Falta menos de uma semana e a escala ainda não foi confirmada. A equipe ainda não foi avisada.",
                    new CorrecaoProblema(
                        CorrecaoProblema.TipoConfirmarEscala,
                        escala.Date,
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
                    TiposProblema.HinoSemTom,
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
            var anterior = escalas[i - 1];
            var atual = escalas[i];
            foreach (var hinoId in atual.HinosIds)
            {
                if (!anterior.HinosIds.Contains(hinoId))
                {
                    continue;
                }

                var hino = contexto.HinoPorId(hinoId);
                problemas.Add(new Problema(
                    TiposProblema.HinoRepetido,
                    atual.Date,
                    $"\"{hino?.Titulo ?? "Hino"}\" repetido em domingos seguidos",
                    $"\"{hino?.Titulo ?? "O hino"}\" tocou em {FormatarData(anterior.Date)} e de novo em {FormatarData(atual.Date)}.",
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
            foreach (var escala in escalas)
            {
                if (escala.AlocacoesPorInstrumento().Values.Contains(musico.Id))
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
                    TiposProblema.MusicoSobrecarregado,
                    null,
                    $"{musico.Name} está sobrecarregado",
                    $"{musico.Name} está escalado em {maxStreak} domingos seguidos ({contexto.ContagemEscalacoes(musico.Id)} no período). Vale dar um descanso.",
                    null));
            }
        }
    }

    private static CorrecaoProblema? CorrecaoSubstituto(
        ContextoAssistente contexto,
        DateOnly data,
        Instrumento instrumento)
    {
        var substitute = SugestorSubstituto.Sugerir(contexto, data, instrumento);
        return substitute is null
            ? null
            : new CorrecaoProblema(
                CorrecaoProblema.TipoSubstituto,
                data,
                instrumento,
                substitute.Id,
                $"Trocar por {substitute.Name}");
    }

    internal static string FormatarData(DateOnly data) => data.ToString("yyyy-MM-dd");
}
