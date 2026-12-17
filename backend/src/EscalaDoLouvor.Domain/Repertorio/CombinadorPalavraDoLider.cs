using System.Globalization;
using System.Text;

namespace EscalaDoLouvor.Domain;

/// <summary>Normalização de texto para comparações sem acento nem caixa.</summary>
public static class NormalizadorTexto
{
    public static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}

/// <summary>Casamento entre a palavra do líder e os hinos do repertório.</summary>
public static class CombinadorPalavraDoLider
{
    /// <summary>
    /// Quantas palavras do líder casam com as palavras-chave/letra do hino.
    /// A comparação é por trecho de texto (substring), sem acento nem caixa,
    /// como no algoritmo original.
    /// </summary>
    public static int Score(Hino hino, string palavraDoLider)
    {
        var words = NormalizadorTexto.Normalize(palavraDoLider)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return 0;
        }

        var haystack = NormalizadorTexto.Normalize(
            $"{string.Join(" ", hino.PalavrasChave)} {hino.Letra}");
        return words.Count(word => haystack.Contains(word, StringComparison.Ordinal));
    }
}
