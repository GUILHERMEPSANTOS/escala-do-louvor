namespace EscalaDoLouvor.Domain;

/// <summary>
/// Dados reais informados pelo Guilherme em 16/12/2026, com as
/// palavras-chave pesquisadas nas cifras públicas em 17/12/2026.
/// Tons da equipe definidos em 17/12/2026: Ele é exaltado em G maior
/// (hino inteiro em G) e Na unção de Deus em F (tom que a equipe toca).
/// Vem cantar louvores segue com tom a definir (referência da gravação: G).
/// </summary>
public static class DadosIniciais
{
    public static IReadOnlyList<Hino> Hinos() =>
    [
        Hino.Create(
            "Ele é exaltado", "G", "F", string.Empty,
            ["exaltado", "rei", "louvor", "reinar", "santo nome"], id: 1).Value,
        Hino.Create(
            "Vem cantar louvores", string.Empty, "G", string.Empty,
            ["louvores", "fé", "vitória", "Mar Vermelho", "profetizar"], id: 2).Value,
        Hino.Create(
            "Na unção de Deus", "F", "Db", string.Empty,
            ["unção", "poder", "glória", "lutas", "fé", "vitória"], id: 3).Value,
    ];

    public static IReadOnlyList<Musico> Musicos() =>
    [
        Musico.Create("Cora", [Instrumento.Violao], id: 1).Value,
        Musico.Create("Samuel", [Instrumento.Teclado], id: 2).Value,
        Musico.Create("André", [Instrumento.Teclado], id: 3).Value,
        Musico.Create("Hudson", [Instrumento.Baixo], id: 4).Value,
        Musico.Create("Isaac", [Instrumento.Baixo], id: 5).Value,
        Musico.Create("Maísa", [Instrumento.Bateria], id: 6).Value,
        Musico.Create("Heitor", [Instrumento.Bateria], id: 7).Value,
        Musico.Create("Guilherme", [Instrumento.Bateria, Instrumento.Guitarra], id: 8).Value,
        Musico.Create("Emerson", [Instrumento.Voz], id: 9).Value,
        Musico.Create("Carol", [Instrumento.Voz], id: 10).Value,
        Musico.Create("Claudinha", [Instrumento.Voz], id: 11).Value,
        Musico.Create("Jaqueline", [Instrumento.Voz], id: 12).Value,
    ];
}
