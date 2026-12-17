using System.Globalization;
using System.Text;

namespace EscalaDoLouvor.Domain;

/// <summary>Normalização de texto para comparações sem acento nem caixa.</summary>
public static class NormalizadorTexto
{
    public static string Normalizar(string texto)
    {
        var decomposed = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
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
    public static int Pontuar(Hino hino, string palavraDoLider)
    {
        var palavras = NormalizadorTexto.Normalizar(palavraDoLider)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (palavras.Length == 0)
        {
            return 0;
        }

        var haystack = NormalizadorTexto.Normalizar(
            $"{string.Join(" ", hino.PalavrasChave)} {hino.Letra}");
        return palavras.Count(palavra => haystack.Contains(palavra, StringComparison.Ordinal));
    }
}
