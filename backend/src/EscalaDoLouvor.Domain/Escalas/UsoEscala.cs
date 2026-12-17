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
        foreach (var plan in escalas.OrderBy(plan => plan.Date))
        {
            foreach (var hinoId in plan.HinosIds)
            {
                var current = uso.GetValueOrDefault(hinoId, UsoHino.Empty);
                uso[hinoId] = new UsoHino(current.VezesUsado + 1, plan.Date);
            }
        }

        return uso;
    }

    public static IReadOnlyDictionary<int, UsoMusico> MusicianUsageFrom(
        IEnumerable<EscalaDomingo> escalas)
    {
        var uso = new Dictionary<int, UsoMusico>();
        foreach (var plan in escalas.OrderBy(plan => plan.Date))
        {
            foreach (var musicoId in plan.AlocacoesPorInstrumento().Values)
            {
                var current = uso.GetValueOrDefault(musicoId, UsoMusico.Empty);
                uso[musicoId] = new UsoMusico(current.VezesEscalado + 1, plan.Date);
            }
        }

        return uso;
    }
}
