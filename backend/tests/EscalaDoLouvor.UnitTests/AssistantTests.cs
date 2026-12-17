using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Porte dos testes de <c>tests/domain/assistant.test.ts</c> (substituto,
/// problemas, explicações, perguntas e resumo de WhatsApp).
/// </summary>
public sealed class AssistantTests
{
    private static readonly IReadOnlyDictionary<Instrument, int> Team =
        new Dictionary<Instrument, int>
        {
            [Instrument.Violao] = 1,
            [Instrument.Teclado] = 3,
            [Instrument.Baixo] = 5,
            [Instrument.Bateria] = 6,
            [Instrument.Guitarra] = 8,
            [Instrument.Voz] = 9,
        };

    private static SundayPlan Plan(
        string date,
        IReadOnlyList<int> hymnIds,
        IReadOnlyDictionary<Instrument, int> assignments,
        bool confirmed = false)
    {
        var plan = SundayPlan.CreateDraft(
            DateOnly.Parse(date), "Unção", hymnIds, assignments).Value;
        if (confirmed)
        {
            plan.Confirm(DateTimeOffset.UtcNow);
        }

        return plan;
    }

    private static AssistantContext Context(
        IReadOnlyList<SundayPlan> plans,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>>? unavailable = null,
        IReadOnlyList<VolunteerResponse>? responses = null) =>
        new(
            SeedData.Hymns(),
            SeedData.Musicians(),
            plans,
            unavailable ?? new Dictionary<int, IReadOnlySet<DateOnly>>(),
            responses ?? [],
            new DateOnly(2026, 12, 17));

    [Fact]
    public void SuggestSubstitute_SugereOOutroTecladistaQuandoOEscaladoRecusa()
    {
        var context = Context(
            [Plan("2026-12-20", [3, 1], Team)],
            responses:
            [
                new VolunteerResponse(
                    new DateOnly(2026, 12, 20), 3, Instrument.Teclado,
                    ResponseStatus.Cannot),
            ]);

        var suggestion = SubstituteSuggester.Suggest(
            context, new DateOnly(2026, 12, 20), Instrument.Teclado);
        Assert.Equal("Samuel", suggestion?.Name);
    }

    [Fact]
    public void SuggestSubstitute_NaoSugereQuemJaEstaEmOutraFuncaoNoDomingo()
    {
        var context = Context([Plan("2026-12-20", [3, 1], Team)]);
        // Guilherme (8) está na guitarra; para bateria resta Heitor.
        var suggestion = SubstituteSuggester.Suggest(
            context, new DateOnly(2026, 12, 20), Instrument.Bateria);
        Assert.Equal("Heitor", suggestion?.Name);
    }

    [Fact]
    public void DetectProblems_DetectaIndisponivelEscaladoEOfereceConserto()
    {
        var unavailable = new Dictionary<int, IReadOnlySet<DateOnly>>
        {
            [3] = new HashSet<DateOnly> { new(2026, 12, 20) },
        };
        var context = Context([Plan("2026-12-20", [3, 1], Team)], unavailable);

        var problems = ProblemDetector.Detect(context);
        var found = problems.SingleOrDefault(
            problem => problem.Kind == ProblemKinds.UnavailableScheduled);
        Assert.NotNull(found);
        Assert.Contains("Samuel", found.Fix?.Label);
    }

    [Fact]
    public void DetectProblems_DetectaHinoSemTomEDomingoProximoSemConfirmar()
    {
        var context = Context([Plan("2026-12-20", [3, 2], Team)]);

        var problems = ProblemDetector.Detect(context);
        Assert.Contains(problems, problem => problem.Kind == ProblemKinds.HymnMissingKey);
        Assert.Contains(problems, problem => problem.Kind == ProblemKinds.UnconfirmedSoon);
    }

    [Fact]
    public void DetectProblems_DetectaRepeticaoEmDomingosSeguidosESobrecarga()
    {
        var plans = new[]
        {
            Plan("2026-12-20", [3, 1], Team),
            Plan("2026-12-27", [3, 2], Team),
            Plan("2027-01-03", [1, 2], Team),
            Plan("2027-01-10", [1, 3], Team),
        };

        var problems = ProblemDetector.Detect(Context(plans));
        Assert.Contains(problems, problem => problem.Kind == ProblemKinds.HymnRepeated);
        Assert.Contains(problems, problem => problem.Kind == ProblemKinds.MusicianOverloaded);
    }

    [Fact]
    public void ExplainPlan_ExplicaAEscolhaDoHinoCitandoAPalavraDoLider()
    {
        var context = Context([Plan("2026-12-20", [3, 1], Team)]);

        var lines = PlanExplainer.ExplainPlan(context, new DateOnly(2026, 12, 20));
        Assert.Contains("Na unção de Deus", lines[0]);
        Assert.Contains("Unção", lines[0]);
    }

    [Fact]
    public void AskAssistant_RespondeQuemEstaSobrecarregado()
    {
        var context = Context(
        [
            Plan("2026-12-20", [3, 1], Team),
            Plan("2026-12-27", [1, 2], Team),
        ]);

        var answer = AssistantQuestions.Answer(context, "Quem está sobrecarregado?");
        Assert.Contains("domingo", answer);
    }

    [Fact]
    public void WhatsAppSummary_TrazHinosComTonsEEquipe()
    {
        var context = Context([Plan("2026-12-20", [3, 1], Team, confirmed: true)]);

        var text = WhatsAppSummaryBuilder.Build(context, new DateOnly(2026, 12, 20));
        Assert.Contains("Na unção de Deus — tom F", text);
        Assert.Contains("Ele é exaltado — tom G", text);
        Assert.Contains("Teclado: André", text);
    }
}
