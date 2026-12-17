using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Hino do repertório. O tom da equipe (<see cref="MusicalKey"/>) vazio
/// significa "a definir". Os contadores de uso não moram aqui: são
/// derivados das escalas (ver <see cref="ScheduleUsage"/>).
/// </summary>
public sealed class Hymn
{
    private readonly List<string> _keywords = [];

    private Hymn()
    {
        Title = string.Empty;
        MusicalKey = string.Empty;
        ReferenceKey = string.Empty;
        Lyrics = string.Empty;
    }

    private Hymn(
        int id,
        string title,
        string musicalKey,
        string referenceKey,
        string lyrics,
        IEnumerable<string> keywords)
    {
        Id = id;
        Title = title;
        MusicalKey = musicalKey;
        ReferenceKey = referenceKey;
        Lyrics = lyrics;
        _keywords.AddRange(keywords);
    }

    public int Id { get; private set; }

    public string Title { get; private set; }

    /// <summary>Tom que a equipe canta. Vazio significa "a definir".</summary>
    public string MusicalKey { get; private set; }

    /// <summary>Tom da gravação de referência, apenas informativo.</summary>
    public string ReferenceKey { get; private set; }

    public string Lyrics { get; private set; }

    public IReadOnlyList<string> Keywords => _keywords;

    public static Result<Hymn> Create(
        string title,
        string musicalKey,
        string referenceKey,
        string lyrics,
        IEnumerable<string> keywords,
        int id = 0)
    {
        var error = ValidateTitle(title);
        if (error is not null)
        {
            return Result.Failure<Hymn>(error);
        }

        return Result.Success(new Hymn(id, title, musicalKey, referenceKey, lyrics, keywords));
    }

    public Result Update(
        string title,
        string musicalKey,
        string referenceKey,
        string lyrics,
        IEnumerable<string> keywords)
    {
        var error = ValidateTitle(title);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        Title = title;
        MusicalKey = musicalKey;
        ReferenceKey = referenceKey;
        Lyrics = lyrics;
        _keywords.Clear();
        _keywords.AddRange(keywords);
        return Result.Success();
    }

    private static Error? ValidateTitle(string title) =>
        string.IsNullOrWhiteSpace(title)
            ? Error.Validation("hymn.title_required", "O campo \"title\" é obrigatório.")
            : null;
}
