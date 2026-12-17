namespace EscalaDoLouvor.Domain;

/// <summary>Funções da equipe de domingo (instrumentos e voz).</summary>
public enum Instrumento
{
    Violao,
    Teclado,
    Baixo,
    Bateria,
    Guitarra,
    Voz,
}

/// <summary>Nomes de exibição das funções, na ordem usada na montagem da equipe.</summary>
public static class Instrumentos
{
    /// <summary>Ordem canônica das funções (a mesma do algoritmo original).</summary>
    public static IReadOnlyList<Instrumento> All { get; } =
    [
        Instrumento.Violao,
        Instrumento.Teclado,
        Instrumento.Baixo,
        Instrumento.Bateria,
        Instrumento.Guitarra,
        Instrumento.Voz,
    ];

    public static string ParaNome(Instrumento instrumento) => instrumento switch
    {
        Instrumento.Violao => "Violão",
        Instrumento.Teclado => "Teclado",
        Instrumento.Baixo => "Baixo",
        Instrumento.Bateria => "Bateria",
        Instrumento.Guitarra => "Guitarra",
        Instrumento.Voz => "Voz",
        _ => throw new ArgumentOutOfRangeException(nameof(instrumento)),
    };

    /// <summary>Converte o nome exibido de volta para a função; lança se desconhecido.</summary>
    public static Instrumento Parse(string name) =>
        TryParse(name, out var instrumento)
            ? instrumento
            : throw new InvalidOperationException($"Função desconhecida: {name}");

    public static bool TryParse(string? name, out Instrumento instrumento)
    {
        foreach (var candidate in All)
        {
            if (ParaNome(candidate) == name)
            {
                instrumento = candidate;
                return true;
            }
        }

        instrumento = default;
        return false;
    }
}
