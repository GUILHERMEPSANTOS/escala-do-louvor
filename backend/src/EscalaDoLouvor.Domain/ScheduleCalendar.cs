namespace EscalaDoLouvor.Domain;

/// <summary>Cálculos de calendário da escala (domingos de período).</summary>
public static class ScheduleCalendar
{
    /// <summary>Domingo da semana da data informada (a própria data, se já for domingo).</summary>
    public static DateOnly SundayOfWeek(DateOnly date) =>
        date.AddDays(-(int)date.DayOfWeek);

    /// <summary>Domingos de um trimestre (13 domingos a partir do primeiro domingo).</summary>
    public static IReadOnlyList<DateOnly> SundaysOfQuarter(DateOnly firstSunday)
    {
        var start = SundayOfWeek(firstSunday);
        var sundays = new List<DateOnly>(13);
        for (var i = 0; i < 13; i++)
        {
            sundays.Add(start.AddDays(7 * i));
        }

        return sundays;
    }

    /// <summary>
    /// Domingos de um mês. Para o mês atual, monta só os domingos restantes:
    /// nunca cria escala para domingo passado.
    /// </summary>
    public static IReadOnlyList<DateOnly> SundaysOfMonth(int year, int month, DateOnly today)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        return SundaysBetween(first, last).Where(sunday => sunday >= today).ToList();
    }

    private static List<DateOnly> SundaysBetween(DateOnly first, DateOnly last)
    {
        var sundays = new List<DateOnly>();
        var cursor = SundayOfWeek(first);
        if (cursor < first)
        {
            cursor = cursor.AddDays(7);
        }

        while (cursor <= last)
        {
            sundays.Add(cursor);
            cursor = cursor.AddDays(7);
        }

        return sundays;
    }
}
