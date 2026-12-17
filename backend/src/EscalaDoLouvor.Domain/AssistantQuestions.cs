using System.Text.RegularExpressions;

namespace EscalaDoLouvor.Domain;

/// <summary>
/// Perguntas em linguagem natural respondidas por regras do domínio (sem
/// modelo externo): sobrecarga, problemas, explicação do próximo domingo,
/// sugestões de hinos por palavra e resumo da semana.
/// </summary>
public static partial class AssistantQuestions
{
    public static string Answer(AssistantContext context, string question)
    {
        var text = TextNormalizer.Normalize(question);
        var plans = context.OrderedPlans();
        var next = plans.FirstOrDefault(plan => plan.Date >= context.Today)
            ?? plans.LastOrDefault();

        if (text.Contains("sobrecarreg", StringComparison.Ordinal))
        {
            return AnswerOverload(context);
        }

        if (text.Contains("problema", StringComparison.Ordinal)
            || text.Contains("errado", StringComparison.Ordinal)
            || text.Contains("conferir", StringComparison.Ordinal))
        {
            return AnswerProblems(context);
        }

        if (text.Contains("por que", StringComparison.Ordinal)
            || text.Contains("porque", StringComparison.Ordinal)
            || text.Contains("explica", StringComparison.Ordinal))
        {
            return next is null
                ? "Ainda não há escala montada para explicar."
                : $"Sobre o domingo {ProblemDetector.FormatDate(next.Date)}:\n{string.Join("\n", PlanExplainer.ExplainPlan(context, next.Date))}";
        }

        if (text.Contains("whatsapp", StringComparison.Ordinal)
            || text.Contains("resumo", StringComparison.Ordinal)
            || text.Contains("mensagem", StringComparison.Ordinal))
        {
            return next is null
                ? "Ainda não há escala montada para resumir."
                : WhatsAppSummaryBuilder.Build(context, next.Date);
        }

        if (text.Contains("hino", StringComparison.Ordinal)
            || text.Contains("suger", StringComparison.Ordinal))
        {
            return AnswerHymnSuggestion(context, question);
        }

        if (next is not null)
        {
            var titles = string.Join(
                " e ",
                next.HymnIds.Select(id => $"\"{context.HymnById(id)?.Title ?? "hino"}\""));
            return $"O próximo domingo é {ProblemDetector.FormatDate(next.Date)}, com {titles} ({(next.IsConfirmed ? "confirmado" : "ainda rascunho")}). Posso explicar a escala, conferir problemas ou montar o resumo para o WhatsApp — é só pedir.";
        }

        return "Ainda não há escalas montadas. Monte o primeiro trimestre na aba Escalas e eu ajudo a conferir tudo.";
    }

    private static string AnswerOverload(AssistantContext context)
    {
        var ranked = context.Musicians
            .Select(musician => (musician.Name, Count: context.ScheduledCount(musician.Id)))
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

    private static string AnswerProblems(AssistantContext context)
    {
        var problems = ProblemDetector.Detect(context);
        if (problems.Count == 0)
        {
            return "Conferi tudo e não encontrei problemas: ninguém indisponível escalado, sem repetições seguidas e sem sobrecarga.";
        }

        return $"Encontrei {problems.Count} ponto(s) para olhar:\n{string.Join("\n", problems.Select(problem => $"- {problem.Title}"))}";
    }

    private static string AnswerHymnSuggestion(AssistantContext context, string question)
    {
        // Extrai o tema da pergunta ("sugere um hino sobre fé" → "fé"),
        // como na expressão regular original: só a primeira ocorrência.
        var words = ThemePrefixRegex().Replace(question, string.Empty, 1);
        var ranked = context.Hymns
            .Select(hymn => (
                Hymn: hymn,
                Score: LeaderWordMatcher.Score(hymn, words),
                Count: context.HymnCount(hymn.Id)))
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Count)
            .ToList();
        var first = ranked.FirstOrDefault();
        if (first.Hymn is null)
        {
            return "O repertório está vazio.";
        }

        var matchNote = first.Score > 0 ? " (combina com a palavra)" : string.Empty;
        return $"Para \"{words.Trim()}\", minha sugestão é \"{first.Hymn.Title}\"{matchNote}, usado {first.Count} vez(es) no período.";
    }

    [GeneratedRegex(@".*?(?:palavra|sobre|de)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex ThemePrefixRegex();
}
