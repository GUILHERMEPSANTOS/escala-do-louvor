namespace EscalaDoLouvor.Domain;

/// <summary>
/// Conteúdo das abas do Excel exportado (Escala, Repertório e Equipe).
/// A escrita do arquivo .xlsx fica na infraestrutura; aqui mora só o
/// conteúdo, para poder ser testado sem biblioteca de planilha.
/// </summary>
public static class LinhasExcel
{
    /// <summary>Aba Escala: um domingo por linha.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Escala(
        IReadOnlyList<EscalaDomingo> escalas,
        IReadOnlyList<Hino> hinos,
        IReadOnlyList<Musico> musicos)
    {
        var hymnById = hinos.ToDictionary(hino => hino.Id);
        var musicianById = musicos.ToDictionary(musico => musico.Id);

        var header = new List<string>
        {
            "Domingo", "Status", "Palavra do líder", "Hino 1", "Hino 2",
        };
        header.AddRange(Instrumentos.Todos.Select(Instrumentos.ParaNome));

        var rows = new List<IReadOnlyList<string>> { header };

        foreach (var escala in escalas)
        {
            var row = new List<string>
            {
                DetectorProblemas.FormatarData(escala.Date),
                escala.EstaConfirmada ? "Confirmada" : "Rascunho",
                escala.PalavraDoLider,
                RotuloHino(hymnById.GetValueOrDefault(escala.HinosIds[0])),
                RotuloHino(hymnById.GetValueOrDefault(escala.HinosIds[1])),
            };
            row.AddRange(Instrumentos.Todos.Select(instrumento =>
            {
                var musicoId = escala.MusicoPara(instrumento);
                return musicoId is null
                    ? string.Empty
                    : musicianById.GetValueOrDefault(musicoId.Value)?.Name ?? string.Empty;
            }));
            rows.Add(row);
        }

        return rows;
    }

    /// <summary>Aba Repertório: hinos, tons e palavras-chave.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Repertorio(
        IReadOnlyList<Hino> hinos,
        IReadOnlyDictionary<int, UsoHino> uso)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "Hino", "Tom da equipe", "Tom de referência", "Palavras-chave", "Vezes cantado" },
        };

        rows.AddRange(hinos.Select(hino => (IReadOnlyList<string>)new[]
        {
            hino.Titulo,
            hino.TomMusical != string.Empty ? hino.TomMusical : "a definir",
            hino.TomReferencia,
            string.Join(", ", hino.PalavrasChave),
            uso.GetValueOrDefault(hino.Id, UsoHino.Empty).VezesUsado.ToString(),
        }));
        return rows;
    }

    /// <summary>Aba Equipe: músicos e cantores por função.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Equipe(
        IReadOnlyList<Musico> musicos,
        IReadOnlyDictionary<int, UsoMusico> uso)
    {
        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "Nome", "Funções", "Vezes escalado" },
        };

        rows.AddRange(musicos.Select(musico => (IReadOnlyList<string>)new[]
        {
            musico.Name,
            string.Join(", ", musico.Instrumentos.Select(Instrumentos.ParaNome)),
            uso.GetValueOrDefault(musico.Id, UsoMusico.Empty).VezesEscalado.ToString(),
        }));
        return rows;
    }

    private static string RotuloHino(Hino? hino)
    {
        if (hino is null)
        {
            return string.Empty;
        }

        var key = hino.TomMusical != string.Empty ? hino.TomMusical : "a definir";
        return $"{hino.Titulo} (tom {key})";
    }
}
