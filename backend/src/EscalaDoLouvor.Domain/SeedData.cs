namespace EscalaDoLouvor.Domain;

/// <summary>
/// Dados reais informados pelo Guilherme em 16/12/2026, com as
/// palavras-chave pesquisadas nas cifras públicas em 17/12/2026.
/// Tons da equipe definidos em 17/12/2026: Ele é exaltado em G maior
/// (hino inteiro em G) e Na unção de Deus em F (tom que a equipe toca).
/// Vem cantar louvores segue com tom a definir (referência da gravação: G).
/// </summary>
public static class SeedData
{
    public static IReadOnlyList<Hymn> Hymns() =>
    [
        Hymn.Create(
            "Ele é exaltado", "G", "F", string.Empty,
            ["exaltado", "rei", "louvor", "reinar", "santo nome"], id: 1).Value,
        Hymn.Create(
            "Vem cantar louvores", string.Empty, "G", string.Empty,
            ["louvores", "fé", "vitória", "Mar Vermelho", "profetizar"], id: 2).Value,
        Hymn.Create(
            "Na unção de Deus", "F", "Db", string.Empty,
            ["unção", "poder", "glória", "lutas", "fé", "vitória"], id: 3).Value,
    ];

    public static IReadOnlyList<Musician> Musicians() =>
    [
        Musician.Create("Cora", [Instrument.Violao], id: 1).Value,
        Musician.Create("Samuel", [Instrument.Teclado], id: 2).Value,
        Musician.Create("André", [Instrument.Teclado], id: 3).Value,
        Musician.Create("Hudson", [Instrument.Baixo], id: 4).Value,
        Musician.Create("Isaac", [Instrument.Baixo], id: 5).Value,
        Musician.Create("Maísa", [Instrument.Bateria], id: 6).Value,
        Musician.Create("Heitor", [Instrument.Bateria], id: 7).Value,
        Musician.Create("Guilherme", [Instrument.Bateria, Instrument.Guitarra], id: 8).Value,
        Musician.Create("Emerson", [Instrument.Voz], id: 9).Value,
        Musician.Create("Carol", [Instrument.Voz], id: 10).Value,
        Musician.Create("Claudinha", [Instrument.Voz], id: 11).Value,
        Musician.Create("Jaqueline", [Instrument.Voz], id: 12).Value,
    ];
}
