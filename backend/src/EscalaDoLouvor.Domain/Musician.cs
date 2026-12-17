using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Músico ou cantor da equipe, com suas funções e datas indisponíveis.
/// Os contadores de escala são derivados das escalas
/// (ver <see cref="ScheduleUsage"/>), não ficam gravados aqui.
/// </summary>
public sealed class Musician
{
    private readonly List<Instrument> _instruments = [];
    private readonly List<MusicianUnavailability> _unavailabilities = [];

    private Musician()
    {
        Name = string.Empty;
    }

    private Musician(int id, string name, IEnumerable<Instrument> instruments)
    {
        Id = id;
        Name = name;
        _instruments.AddRange(instruments);
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public IReadOnlyList<Instrument> Instruments => _instruments;

    public IReadOnlyList<MusicianUnavailability> Unavailabilities => _unavailabilities;

    public static Result<Musician> Create(
        string name,
        IEnumerable<Instrument> instruments,
        int id = 0)
    {
        var distinct = instruments.Distinct().ToList();
        var error = Validate(name, distinct);
        if (error is not null)
        {
            return Result.Failure<Musician>(error);
        }

        return Result.Success(new Musician(id, name, distinct));
    }

    public Result Update(string name, IEnumerable<Instrument> instruments)
    {
        var distinct = instruments.Distinct().ToList();
        var error = Validate(name, distinct);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        Name = name;
        _instruments.Clear();
        _instruments.AddRange(distinct);
        return Result.Success();
    }

    public bool Plays(Instrument instrument) => _instruments.Contains(instrument);

    public bool IsUnavailableOn(DateOnly date) =>
        _unavailabilities.Any(item => item.Date == date);

    /// <summary>Substitui o conjunto de datas indisponíveis (sem duplicatas, ordenado).</summary>
    public void SetUnavailableDates(IEnumerable<DateOnly> dates)
    {
        var sorted = dates.Distinct().OrderBy(date => date).ToList();
        _unavailabilities.RemoveAll(item => !sorted.Contains(item.Date));
        foreach (var date in sorted)
        {
            if (!IsUnavailableOn(date))
            {
                _unavailabilities.Add(new MusicianUnavailability(Id, date));
            }
        }
    }

    private static Error? Validate(string name, IReadOnlyCollection<Instrument> instruments)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Error.Validation("musician.name_required", "O campo \"name\" é obrigatório.");
        }

        if (instruments.Count == 0)
        {
            return Error.Validation(
                "musician.instruments_required",
                "Informe pelo menos uma função (instrumento ou voz).");
        }

        return null;
    }
}

/// <summary>Data em que a pessoa não pode tocar/cantar.</summary>
public sealed class MusicianUnavailability
{
    private MusicianUnavailability()
    {
    }

    public MusicianUnavailability(int musicianId, DateOnly date)
    {
        MusicianId = musicianId;
        Date = date;
    }

    public int MusicianId { get; private set; }

    public DateOnly Date { get; private set; }
}
