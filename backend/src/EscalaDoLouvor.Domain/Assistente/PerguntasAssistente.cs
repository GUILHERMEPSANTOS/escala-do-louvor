using System.Text.RegularExpressions;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Perguntas em linguagem natural respondidas por regras do domínio (sem
/// modelo externo): sobrecarga, problemas, explicação do próximo domingo,
/// sugestões de hinos por palavra e resumo da semana.
/// </summary>
public static partial class PerguntasAssistente
{
    public static string Resposta(ContextoAssistente contexto, string pergunta)
    {
        var text = NormalizadorTexto.Normalize(pergunta);
        var escalas = contexto.EscalasOrdenadas();
        var next = escalas.FirstOrDefault(plan => plan.Date >= contexto.Today)
            ?? escalas.LastOrDefault();

        if (text.Contains("sobrecarreg", StringComparison.Ordinal))
        {
            return ResponderSobrecarga(contexto);
        }

        if (text.Contains("problema", StringComparison.Ordinal)
            || text.Contains("errado", StringComparison.Ordinal)
            || text.Contains("conferir", StringComparison.Ordinal))
        {
            return ResponderProblemas(contexto);
        }

        if (text.Contains("por que", StringComparison.Ordinal)
            || text.Contains("porque", StringComparison.Ordinal)
            || text.Contains("explica", StringComparison.Ordinal))
        {
            return next is null
                ? "Ainda não há escala montada para explicar."
                : $"Sobre o domingo {DetectorProblemas.FormatarData(next.Date)}:\n{string.Join("\n", ExplicadorEscala.ExplicarEscala(contexto, next.Date))}";
        }

        if (text.Contains("whatsapp", StringComparison.Ordinal)
            || text.Contains("resumo", StringComparison.Ordinal)
            || text.Contains("mensagem", StringComparison.Ordinal))
        {
            return next is null
                ? "Ainda não há escala montada para resumir."
                : ConstrutorResumoWhatsApp.Build(contexto, next.Date);
        }

        if (text.Contains("hino", StringComparison.Ordinal)
            || text.Contains("suger", StringComparison.Ordinal))
        {
            return ResponderSugestaoHinos(contexto, pergunta);
        }

        if (next is not null)
        {
            var titles = string.Join(
                " e ",
                next.HinosIds.Select(id => $"\"{contexto.HinoPorId(id)?.Titulo ?? "hino"}\""));
            return $"O próximo domingo é {DetectorProblemas.FormatarData(next.Date)}, com {titles} ({(next.EstaConfirmada ? "confirmado" : "ainda rascunho")}). Posso explicar a escala, conferir problemas ou montar o resumo para o WhatsApp — é só pedir.";
        }

        return "Ainda não há escalas montadas. Monte o primeiro trimestre na aba Escalas e eu ajudo a conferir tudo.";
    }

    private static string ResponderSobrecarga(ContextoAssistente contexto)
    {
        var ranked = contexto.Musicos
            .Select(musico => (musico.Name, Count: contexto.ContagemEscalacoes(musico.Id)))
            .OrderByDescending(item => item.Count)
            .ToList();
        var top = ranked.FirstOrDefault();
        if (top.Name is null || top.Count == 0)
        {
            return "Ninguém está sobrecarregado: ainda não há escalas montadas.";
        }

        var following = string.Join(
            ", ",
            ranked.Skip(1).Take(3).Select(item => $"{item.Name} ({item.Count})"));
        return $"Quem mais toca no período é {top.Name} ({top.Count} domingo(s)). Na sequência: {following}.";
    }

    private static string ResponderProblemas(ContextoAssistente contexto)
    {
        var problemas = DetectorProblemas.Detect(contexto);
        if (problemas.Count == 0)
        {
            return "Conferi tudo e não encontrei problemas: ninguém indisponível escalado, sem repetições seguidas e sem sobrecarga.";
        }

        return $"Encontrei {problemas.Count} ponto(s) para olhar:\n{string.Join("\n", problemas.Select(problema => $"- {problema.Titulo}"))}";
    }

    private static string ResponderSugestaoHinos(ContextoAssistente contexto, string pergunta)
    {
        // Extrai o tema da pergunta ("sugere um hino sobre fé" → "fé"),
        // como na expressão regular original: só a primeira ocorrência.
        var words = ThemePrefixRegex().Replace(pergunta, string.Empty, 1);
        var ranked = contexto.Hinos
            .Select(hino => (
                Hino: hino,
                Score: CombinadorPalavraDoLider.Score(hino, words),
                Count: contexto.ContagemHino(hino.Id)))
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Count)
            .ToList();
        var first = ranked.FirstOrDefault();
        if (first.Hino is null)
        {
            return "O repertório está vazio.";
        }

        var matchNote = first.Score > 0 ? " (combina com a palavra)" : string.Empty;
        return $"Para \"{words.Trim()}\", minha sugestão é \"{first.Hino.Titulo}\"{matchNote}, usado {first.Count} vez(es) no período.";
    }

    [GeneratedRegex(@".*?(?:palavra|sobre|de)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex ThemePrefixRegex();
}
