using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Cobertura adicional das perguntas do assistente e da detecção de
/// problemas (ramos não exercitados pelos testes portados).
/// </summary>
public sealed class AssistantQuestionsTests
{
    private static ContextoAssistente Context(IReadOnlyList<EscalaDomingo> escalas) => new(
        DadosIniciais.Hinos(),
        DadosIniciais.Musicos(),
        escalas,
        new Dictionary<int, IReadOnlySet<DateOnly>>(),
        [],
        new DateOnly(2026, 12, 17));

    private static EscalaDomingo Plan(string data, IReadOnlyList<int> hinosIds) =>
        EscalaDomingo.CriarRascunho(
            DateOnly.Parse(data),
            "Poder",
            hinosIds,
            new Dictionary<Instrumento, int> { [Instrumento.Teclado] = 3 }).Value;

    [Fact]
    public void Answer_SemEscalasExplicaQueAindaNaoHaNadaMontado()
    {
        var answer = PerguntasAssistente.Resposta(Context([]), "Oi");
        Assert.Equal(
            "Ainda não há escalas montadas. Monte o primeiro trimestre na aba Escalas e eu ajudo a conferir tudo.",
            answer);
    }

    [Fact]
    public void Answer_PerguntaSobreProblemasListaOsTitulos()
    {
        var contexto = Context([Plan("2026-12-20", [3, 2])]);
        var answer = PerguntasAssistente.Resposta(contexto, "Conferir problemas");
        Assert.Contains("ponto(s) para olhar", answer);
        Assert.Contains("sem tom definido", answer);
    }

    [Fact]
    public void Answer_PerguntaSobreHinoSugereOHinoQueCasaComAPalavra()
    {
        var contexto = Context([Plan("2026-12-20", [3, 2])]);
        var answer = PerguntasAssistente.Resposta(contexto, "Sugere um hino sobre poder");
        Assert.Contains("Na unção de Deus", answer);
        Assert.Contains("(combina com a palavra)", answer);
    }

    [Fact]
    public void Answer_PerguntaGenericaResumeOProximoDomingo()
    {
        var contexto = Context([Plan("2026-12-20", [3, 2])]);
        var answer = PerguntasAssistente.Resposta(contexto, "E aí?");
        Assert.Contains("O próximo domingo é 2026-12-20", answer);
        Assert.Contains("Na unção de Deus", answer);
        Assert.Contains("ainda rascunho", answer);
    }

    [Fact]
    public void DetectProblems_FuncaoVaziaComCandidatoGeraProblemaComConserto()
    {
        var contexto = Context([Plan("2026-12-20", [3, 1])]);
        var problemas = DetectorProblemas.Detectar(contexto);
        var empty = problemas.SingleOrDefault(
            problema => problema.Kind == TiposProblema.InstrumentoVazio
                && problema.Titulo.Contains("Violão"));
        Assert.NotNull(empty);
        Assert.Equal("Trocar por Cora", empty.Correcao?.Rotulo);
    }

    [Fact]
    public void DetectProblems_RecusaSemTrocaGeraProblemaDeclined()
    {
        var escala = Plan("2026-12-20", [3, 1]);
        var contexto = new ContextoAssistente(
            DadosIniciais.Hinos(),
            DadosIniciais.Musicos(),
            [escala],
            new Dictionary<int, IReadOnlySet<DateOnly>>(),
            [
                new RespostaVoluntario(
                    new DateOnly(2026, 12, 20), 3, Instrumento.Teclado,
                    StatusResposta.Cannot),
            ],
            new DateOnly(2026, 12, 17));

        var problemas = DetectorProblemas.Detectar(contexto);
        var declined = problemas.SingleOrDefault(
            problema => problema.Kind == TiposProblema.RecusaEscalado);
        Assert.NotNull(declined);
        Assert.Equal("Trocar por Samuel", declined.Correcao?.Rotulo);
    }

    [Fact]
    public void ExplainPlan_DomingoNaoMontadoRetornaMensagemOriginal()
    {
        var linhas = ExplicadorEscala.ExplicarEscala(Context([]), new DateOnly(2026, 12, 20));
        Assert.Equal(["Este domingo ainda não foi montado."], linhas);
    }
}
