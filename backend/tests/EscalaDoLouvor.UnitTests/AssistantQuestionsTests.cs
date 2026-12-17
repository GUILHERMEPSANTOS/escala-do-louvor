using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Cobertura adicional das perguntas do assistente e da detecção de
/// problemas (ramos não exercitados pelos testes portados).
/// </summary>
public sealed class AssistantQuestionsTests
{
    private static AssistantContext Context(IReadOnlyList<SundayPlan> plans) => new(
        SeedData.Hymns(),
        SeedData.Musicians(),
        plans,
        new Dictionary<int, IReadOnlySet<DateOnly>>(),
        [],
        new DateOnly(2026, 12, 17));

    private static SundayPlan Plan(string date, IReadOnlyList<int> hymnIds) =>
        SundayPlan.CreateDraft(
            DateOnly.Parse(date),
            "Poder",
            hymnIds,
            new Dictionary<Instrument, int> { [Instrument.Teclado] = 3 }).Value;

    [Fact]
    public void Answer_SemEscalasExplicaQueAindaNaoHaNadaMontado()
    {
        var answer = AssistantQuestions.Answer(Context([]), "Oi");
        Assert.Equal(
            "Ainda não há escalas montadas. Monte o primeiro trimestre na aba Escalas e eu ajudo a conferir tudo.",
            answer);
    }

    [Fact]
    public void Answer_PerguntaSobreProblemasListaOsTitulos()
    {
        var context = Context([Plan("2026-12-20", [3, 2])]);
        var answer = AssistantQuestions.Answer(context, "Conferir problemas");
        Assert.Contains("ponto(s) para olhar", answer);
        Assert.Contains("sem tom definido", answer);
    }

    [Fact]
    public void Answer_PerguntaSobreHinoSugereOHinoQueCasaComAPalavra()
    {
        var context = Context([Plan("2026-12-20", [3, 2])]);
        var answer = AssistantQuestions.Answer(context, "Sugere um hino sobre poder");
        Assert.Contains("Na unção de Deus", answer);
        Assert.Contains("(combina com a palavra)", answer);
    }

    [Fact]
    public void Answer_PerguntaGenericaResumeOProximoDomingo()
    {
        var context = Context([Plan("2026-12-20", [3, 2])]);
        var answer = AssistantQuestions.Answer(context, "E aí?");
        Assert.Contains("O próximo domingo é 2026-12-20", answer);
        Assert.Contains("Na unção de Deus", answer);
        Assert.Contains("ainda rascunho", answer);
    }

    [Fact]
    public void DetectProblems_FuncaoVaziaComCandidatoGeraProblemaComConserto()
    {
        var context = Context([Plan("2026-12-20", [3, 1])]);
        var problems = ProblemDetector.Detect(context);
        var empty = problems.SingleOrDefault(
            problem => problem.Kind == ProblemKinds.EmptyInstrument
                && problem.Title.Contains("Violão"));
        Assert.NotNull(empty);
        Assert.Equal("Trocar por Cora", empty.Fix?.Label);
    }

    [Fact]
    public void DetectProblems_RecusaSemTrocaGeraProblemaDeclined()
    {
        var plan = Plan("2026-12-20", [3, 1]);
        var context = new AssistantContext(
            SeedData.Hymns(),
            SeedData.Musicians(),
            [plan],
            new Dictionary<int, IReadOnlySet<DateOnly>>(),
            [
                new VolunteerResponse(
                    new DateOnly(2026, 12, 20), 3, Instrument.Teclado,
                    ResponseStatus.Cannot),
            ],
            new DateOnly(2026, 12, 17));

        var problems = ProblemDetector.Detect(context);
        var declined = problems.SingleOrDefault(
            problem => problem.Kind == ProblemKinds.DeclinedScheduled);
        Assert.NotNull(declined);
        Assert.Equal("Trocar por Samuel", declined.Fix?.Label);
    }

    [Fact]
    public void ExplainPlan_DomingoNaoMontadoRetornaMensagemOriginal()
    {
        var lines = PlanExplainer.ExplainPlan(Context([]), new DateOnly(2026, 12, 20));
        Assert.Equal(["Este domingo ainda não foi montado."], lines);
    }
}
