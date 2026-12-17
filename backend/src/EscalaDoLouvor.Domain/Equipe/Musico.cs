using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Músico ou cantor da equipe, com suas funções e datas indisponíveis.
/// Os contadores de escala são derivados das escalas
/// (ver <see cref="UsoEscala"/>), não ficam gravados aqui.
/// </summary>
public sealed class Musico
{
    private readonly List<Instrumento> _instruments = [];
    private readonly List<IndisponibilidadeMusico> _unavailabilities = [];

    private Musico()
    {
        Name = string.Empty;
    }

    private Musico(int id, string name, IEnumerable<Instrumento> instruments)
    {
        Id = id;
        Name = name;
        _instruments.AddRange(instruments);
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public IReadOnlyList<Instrumento> Instrumentos => _instruments;

    public IReadOnlyList<IndisponibilidadeMusico> Indisponibilidades => _unavailabilities;

    public static Result<Musico> Create(
        string name,
        IEnumerable<Instrumento> instruments,
        int id = 0)
    {
        var distinct = instruments.Distinct().ToList();
        var error = Validate(name, distinct);
        if (error is not null)
        {
            return Result.Failure<Musico>(error);
        }

        return Result.Success(new Musico(id, name, distinct));
    }

    public Result Update(string name, IEnumerable<Instrumento> instruments)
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

    public bool Toca(Instrumento instrumento) => _instruments.Contains(instrumento);

    public bool EstaIndisponivelEm(DateOnly date) =>
        _unavailabilities.Any(item => item.Date == date);

    /// <summary>Substitui o conjunto de datas indisponíveis (sem duplicatas, ordenado).</summary>
    public void DefinirDatasIndisponiveis(IEnumerable<DateOnly> dates)
    {
        var sorted = dates.Distinct().OrderBy(date => date).ToList();
        _unavailabilities.RemoveAll(item => !sorted.Contains(item.Date));
        foreach (var date in sorted)
        {
            if (!EstaIndisponivelEm(date))
            {
                _unavailabilities.Add(new IndisponibilidadeMusico(Id, date));
            }
        }
    }

    private static Error? Validate(string name, IReadOnlyCollection<Instrumento> instruments)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Error.Validation("musico.name_required", "O campo \"name\" é obrigatório.");
        }

        if (instruments.Count == 0)
        {
            return Error.Validation(
                "musico.instruments_required",
                "Informe pelo menos uma função (instrumento ou voz).");
        }

        return null;
    }
}

/// <summary>Data em que a pessoa não pode tocar/cantar.</summary>
public sealed class IndisponibilidadeMusico
{
    private IndisponibilidadeMusico()
    {
    }

    public IndisponibilidadeMusico(int musicoId, DateOnly date)
    {
        MusicoId = musicoId;
        Date = date;
    }

    public int MusicoId { get; private set; }

    public DateOnly Date { get; private set; }
}
