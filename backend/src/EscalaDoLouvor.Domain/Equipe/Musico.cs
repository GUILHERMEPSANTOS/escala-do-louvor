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

    private Musico(int id, string nome, IEnumerable<Instrumento> instruments)
    {
        Id = id;
        Name = nome;
        _instruments.AddRange(instruments);
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public IReadOnlyList<Instrumento> Instrumentos => _instruments;

    public IReadOnlyList<IndisponibilidadeMusico> Indisponibilidades => _unavailabilities;

    public static Result<Musico> Create(
        string nome,
        IEnumerable<Instrumento> instruments,
        int id = 0)
    {
        var distintos = instruments.Distinct().ToList();
        var erro = Validate(nome, distintos);
        if (erro is not null)
        {
            return Result.Failure<Musico>(erro);
        }

        return Result.Success(new Musico(id, nome, distintos));
    }

    public Result Update(string nome, IEnumerable<Instrumento> instruments)
    {
        var distintos = instruments.Distinct().ToList();
        var erro = Validate(nome, distintos);
        if (erro is not null)
        {
            return Result.Failure(erro);
        }

        Name = nome;
        _instruments.Clear();
        _instruments.AddRange(distintos);
        return Result.Success();
    }

    public bool Toca(Instrumento instrumento) => _instruments.Contains(instrumento);

    public bool EstaIndisponivelEm(DateOnly data) =>
        _unavailabilities.Any(item => item.Date == data);

    /// <summary>Substitui o conjunto de datas indisponíveis (sem duplicatas, ordenado).</summary>
    public void DefinirDatasIndisponiveis(IEnumerable<DateOnly> datas)
    {
        var ordenados = datas.Distinct().OrderBy(data => data).ToList();
        _unavailabilities.RemoveAll(item => !ordenados.Contains(item.Date));
        foreach (var data in ordenados)
        {
            if (!EstaIndisponivelEm(data))
            {
                _unavailabilities.Add(new IndisponibilidadeMusico(Id, data));
            }
        }
    }

    private static Error? Validate(string nome, IReadOnlyCollection<Instrumento> instruments)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            return Error.Validation("musico.name_required", "O campo \"nome\" é obrigatório.");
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

    public IndisponibilidadeMusico(int musicoId, DateOnly data)
    {
        MusicoId = musicoId;
        Date = data;
    }

    public int MusicoId { get; private set; }

    public DateOnly Date { get; private set; }
}
