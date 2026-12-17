namespace EscalaDoLouvor.Domain;

/// <summary>Uso acumulado de um hino nas escalas consideradas.</summary>
public sealed record UsoHino(int VezesUsado, DateOnly? UltimaDataUso)
{
    public static UsoHino Empty { get; } = new(0, null);
}

/// <summary>Escalações acumuladas de uma pessoa nas escalas consideradas.</summary>
public sealed record UsoMusico(int VezesEscalado, DateOnly? UltimaDataEscalado)
{
    public static UsoMusico Empty { get; } = new(0, null);
}

/// <summary>
/// Contadores derivados das escalas: quantas vezes cada hino foi cantado e
/// cada pessoa foi escalada, e quando foi a última vez. São calculados a
/// partir dos planos (nunca gravados), para não divergirem da escala real.
/// </summary>
public static class UsoEscala
{
    public static IReadOnlyDictionary<int, UsoHino> HymnUsageFrom(
        IEnumerable<EscalaDomingo> escalas)
    {
        var uso = new Dictionary<int, UsoHino>();
        foreach (var escala in escalas.OrderBy(escala => escala.Date))
        {
            foreach (var hinoId in escala.HinosIds)
            {
                var atual = uso.GetValueOrDefault(hinoId, UsoHino.Empty);
                uso[hinoId] = new UsoHino(atual.VezesUsado + 1, escala.Date);
            }
        }

        return uso;
    }

    public static IReadOnlyDictionary<int, UsoMusico> MusicianUsageFrom(
        IEnumerable<EscalaDomingo> escalas)
    {
        var uso = new Dictionary<int, UsoMusico>();
        foreach (var escala in escalas.OrderBy(escala => escala.Date))
        {
            foreach (var musicoId in escala.AlocacoesPorInstrumento().Values)
            {
                var atual = uso.GetValueOrDefault(musicoId, UsoMusico.Empty);
                uso[musicoId] = new UsoMusico(atual.VezesEscalado + 1, escala.Date);
            }
        }

        return uso;
    }
}
