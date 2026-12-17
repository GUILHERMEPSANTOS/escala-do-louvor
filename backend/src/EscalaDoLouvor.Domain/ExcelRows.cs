namespace EscalaDoLouvor.Domain;

/// <summary>
/// Conteúdo das abas do Excel exportado (Escala, Repertório e Equipe).
/// A escrita do arquivo .xlsx fica na infraestrutura; aqui mora só o
/// conteúdo, para poder ser testado sem biblioteca de planilha.
/// </summary>
public static class ExcelRows
{
    /// <summary>Aba Escala: um domingo por linha.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Escala(
        IReadOnlyList<SundayPlan> plans,
        IReadOnlyList<Hymn> hymns,
        IReadOnlyList<Musician> musicians)
    {
        var hymnById = hymns.ToDictionary(hymn => hymn.Id);
        var musicianById = musicians.ToDictionary(musician => musician.Id);

        var header = new List<string>
        {
            "Domingo", "Status", "Palavra do líder", "Hino 1", "Hino 2",
        };
        header.AddRange(Instruments.All.Select(Instruments.ToName));

        var rows = new List<IReadOnlyList<string>> { header };

        foreach (var plan in plans)
        {
            var row = new List<string>
            {
                ProblemDetector.FormatDate(plan.Date),
                plan.IsConfirmed ? "Confirmada" : "Rascunho",
                plan.LeaderWords,
                HymnLabel(hymnById.GetValueOrDefault(plan.HymnIds[0])),
                HymnLabel(hymnById.GetValueOrDefault(plan.HymnIds[1])),
            };
            row.AddRange(Instruments.All.Select(instrument =>
            {
                var musicianId = plan.MusicianFor(instrument);
                return musicianId is null
                    ? string.Empty
                    : musicianById.GetValueOrDefault(musicianId.Value)?.Name ?? string.Empty;
            }));
            rows.Add(row);
        }

        return rows;
    }

    /// <summary>Aba Repertório: hinos, tons e palavras-chave.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Repertorio(
        IReadOnlyList<Hymn> hymns,
        IReadOnlyDictionary<int, HymnUsage> usage)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "Hino", "Tom da equipe", "Tom de referência", "Palavras-chave", "Vezes cantado" },
        };

        rows.AddRange(hymns.Select(hymn => (IReadOnlyList<string>)new[]
        {
            hymn.Title,
            hymn.MusicalKey != string.Empty ? hymn.MusicalKey : "a definir",
            hymn.ReferenceKey,
            string.Join(", ", hymn.Keywords),
            usage.GetValueOrDefault(hymn.Id, HymnUsage.Empty).TimesUsed.ToString(),
        }));
        return rows;
    }

    /// <summary>Aba Equipe: músicos e cantores por função.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Equipe(
        IReadOnlyList<Musician> musicians,
        IReadOnlyDictionary<int, MusicianUsage> usage)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "Nome", "Funções", "Vezes escalado" },
        };

        rows.AddRange(musicians.Select(musician => (IReadOnlyList<string>)new[]
        {
            musician.Name,
            string.Join(", ", musician.Instruments.Select(Instruments.ToName)),
            usage.GetValueOrDefault(musician.Id, MusicianUsage.Empty).TimesScheduled.ToString(),
        }));
        return rows;
    }

    private static string HymnLabel(Hymn? hymn)
    {
        if (hymn is null)
        {
            return string.Empty;
        }

        var key = hymn.MusicalKey != string.Empty ? hymn.MusicalKey : "a definir";
        return $"{hymn.Title} (tom {key})";
    }
}
