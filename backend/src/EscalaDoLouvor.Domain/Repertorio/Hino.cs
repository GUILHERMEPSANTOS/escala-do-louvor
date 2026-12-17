using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Hino do repertório. O tom da equipe (<see cref="TomMusical"/>) vazio
/// significa "a definir". Os contadores de uso não moram aqui: são
/// derivados das escalas (ver <see cref="UsoEscala"/>).
/// </summary>
public sealed class Hino
{
    private readonly List<string> _keywords = [];

    private Hino()
    {
        Titulo = string.Empty;
        TomMusical = string.Empty;
        TomReferencia = string.Empty;
        Letra = string.Empty;
    }

    private Hino(
        int id,
        string title,
        string tomMusical,
        string tomReferencia,
        string letra,
        IEnumerable<string> palavrasChave)
    {
        Id = id;
        Titulo = title;
        TomMusical = tomMusical;
        TomReferencia = tomReferencia;
        Letra = letra;
        _keywords.AddRange(palavrasChave);
    }

    public int Id { get; private set; }

    public string Titulo { get; private set; }

    /// <summary>Tom que a equipe canta. Vazio significa "a definir".</summary>
    public string TomMusical { get; private set; }

    /// <summary>Tom da gravação de referência, apenas informativo.</summary>
    public string TomReferencia { get; private set; }

    public string Letra { get; private set; }

    public IReadOnlyList<string> PalavrasChave => _keywords;

    public static Result<Hino> Create(
        string title,
        string tomMusical,
        string tomReferencia,
        string letra,
        IEnumerable<string> palavrasChave,
        int id = 0)
    {
        var error = ValidateTitle(title);
        if (error is not null)
        {
            return Result.Failure<Hino>(error);
        }

        return Result.Success(new Hino(id, title, tomMusical, tomReferencia, letra, palavrasChave));
    }

    public Result Update(
        string title,
        string tomMusical,
        string tomReferencia,
        string letra,
        IEnumerable<string> palavrasChave)
    {
        var error = ValidateTitle(title);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        Titulo = title;
        TomMusical = tomMusical;
        TomReferencia = tomReferencia;
        Letra = letra;
        _keywords.Clear();
        _keywords.AddRange(palavrasChave);
        return Result.Success();
    }

    private static Error? ValidateTitle(string title) =>
        string.IsNullOrWhiteSpace(title)
            ? Error.Validation("hino.title_required", "O campo \"title\" é obrigatório.")
            : null;
}
