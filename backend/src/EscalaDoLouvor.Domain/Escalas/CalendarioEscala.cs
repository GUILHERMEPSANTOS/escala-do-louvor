namespace EscalaDoLouvor.Domain;

/// <summary>Cálculos de calendário da escala (domingos de período).</summary>
public static class CalendarioEscala
{
    /// <summary>Domingo da semana da data informada (a própria data, se já for domingo).</summary>
    public static DateOnly DomingoDaSemana(DateOnly data) =>
        data.AddDays(-(int)data.DayOfWeek);

    /// <summary>Domingos de um trimestre (13 domingos a partir do primeiro domingo).</summary>
    public static IReadOnlyList<DateOnly> DomingosDoTrimestre(DateOnly firstSunday)
    {
        var start = DomingoDaSemana(firstSunday);
        var domingos = new List<DateOnly>(13);
        for (var i = 0; i < 13; i++)
        {
            domingos.Add(start.AddDays(7 * i));
        }

        return domingos;
    }

    /// <summary>
    /// Domingos de um mês. Para o mês atual, monta só os domingos restantes:
    /// nunca cria escala para domingo passado.
    /// </summary>
    public static IReadOnlyList<DateOnly> DomingosDoMes(int ano, int mes, DateOnly hoje)
    {
        var first = new DateOnly(ano, mes, 1);
        var last = first.AddMonths(1).AddDays(-1);
        return DomingosEntre(first, last).Where(domingo => domingo >= hoje).ToList();
    }

    private static List<DateOnly> DomingosEntre(DateOnly first, DateOnly last)
    {
        var domingos = new List<DateOnly>();
        var cursor = DomingoDaSemana(first);
        if (cursor < first)
        {
            cursor = cursor.AddDays(7);
        }

        while (cursor <= last)
        {
            domingos.Add(cursor);
            cursor = cursor.AddDays(7);
        }

        return domingos;
    }
}
