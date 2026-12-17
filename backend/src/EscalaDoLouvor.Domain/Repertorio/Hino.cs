using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Hino do repertório. O tom da equipe (<see cref="TomMusical"/>) vazio
/// significa "a definir". Os contadores de uso não moram aqui: são
/// derivados das escalas (ver <see cref="UsoEscala"/>).
/// </summary>
public sealed class Hino
{
    private readonly List<string> _palavrasChave = [];

    private Hino()
    {
        Titulo = string.Empty;
        TomMusical = string.Empty;
        TomReferencia = string.Empty;
        Letra = string.Empty;
    }

    private Hino(
        int id,
        string titulo,
        string tomMusical,
        string tomReferencia,
        string letra,
        IEnumerable<string> palavrasChave)
    {
        Id = id;
        Titulo = titulo;
        TomMusical = tomMusical;
        TomReferencia = tomReferencia;
        Letra = letra;
        _palavrasChave.AddRange(palavrasChave);
    }

    public int Id { get; private set; }

    public string Titulo { get; private set; }

    /// <summary>Tom que a equipe canta. Vazio significa "a definir".</summary>
    public string TomMusical { get; private set; }

    /// <summary>Tom da gravação de referência, apenas informativo.</summary>
    public string TomReferencia { get; private set; }

    public string Letra { get; private set; }

    public IReadOnlyList<string> PalavrasChave => _palavrasChave;

    public static Result<Hino> Criar(
        string titulo,
        string tomMusical,
        string tomReferencia,
        string letra,
        IEnumerable<string> palavrasChave,
        int id = 0)
    {
        var erro = ValidarTitulo(titulo);
        if (erro is not null)
        {
            return Result.Failure<Hino>(erro);
        }

        return Result.Success(new Hino(id, titulo, tomMusical, tomReferencia, letra, palavrasChave));
    }

    public Result Atualizar(
        string titulo,
        string tomMusical,
        string tomReferencia,
        string letra,
        IEnumerable<string> palavrasChave)
    {
        var erro = ValidarTitulo(titulo);
        if (erro is not null)
        {
            return Result.Failure(erro);
        }

        Titulo = titulo;
        TomMusical = tomMusical;
        TomReferencia = tomReferencia;
        Letra = letra;
        _palavrasChave.Clear();
        _palavrasChave.AddRange(palavrasChave);
        return Result.Success();
    }

    private static Error? ValidarTitulo(string titulo) =>
        string.IsNullOrWhiteSpace(titulo)
            ? Error.Validation("hino.title_required", "O campo \"titulo\" é obrigatório.")
            : null;
}
