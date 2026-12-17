namespace EscalaDoLouvor.Domain;

/// <summary>Funções da equipe de domingo (instrumentos e voz).</summary>
public enum Instrument
{
    Violao,
    Teclado,
    Baixo,
    Bateria,
    Guitarra,
    Voz,
}

/// <summary>Nomes de exibição das funções, na ordem usada na montagem da equipe.</summary>
public static class Instruments
{
    /// <summary>Ordem canônica das funções (a mesma do algoritmo original).</summary>
    public static IReadOnlyList<Instrument> All { get; } =
    [
        Instrument.Violao,
        Instrument.Teclado,
        Instrument.Baixo,
        Instrument.Bateria,
        Instrument.Guitarra,
        Instrument.Voz,
    ];

    public static string ToName(Instrument instrument) => instrument switch
    {
        Instrument.Violao => "Violão",
        Instrument.Teclado => "Teclado",
        Instrument.Baixo => "Baixo",
        Instrument.Bateria => "Bateria",
        Instrument.Guitarra => "Guitarra",
        Instrument.Voz => "Voz",
        _ => throw new ArgumentOutOfRangeException(nameof(instrument)),
    };

    /// <summary>Converte o nome exibido de volta para a função; lança se desconhecido.</summary>
    public static Instrument Parse(string name) =>
        TryParse(name, out var instrument)
            ? instrument
            : throw new InvalidOperationException($"Função desconhecida: {name}");

    public static bool TryParse(string? name, out Instrument instrument)
    {
        foreach (var candidate in All)
        {
            if (ToName(candidate) == name)
            {
                instrument = candidate;
                return true;
            }
        }

        instrument = default;
        return false;
    }
}
