using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Porte dos testes de <c>tests/domain/assistant.test.ts</c> (substituto,
/// problemas, explicações, perguntas e resumo de WhatsApp).
/// </summary>
public sealed class AssistantTests
{
    private static readonly IReadOnlyDictionary<Instrumento, int> Team =
        new Dictionary<Instrumento, int>
        {
            [Instrumento.Violao] = 1,
            [Instrumento.Teclado] = 3,
            [Instrumento.Baixo] = 5,
            [Instrumento.Bateria] = 6,
            [Instrumento.Guitarra] = 8,
            [Instrumento.Voz] = 9,
        };

    private static EscalaDomingo Plan(
        string data,
        IReadOnlyList<int> hinosIds,
        IReadOnlyDictionary<Instrumento, int> alocacoes,
        bool confirmed = false)
    {
        var escala = EscalaDomingo.CriarRascunho(
            DateOnly.Parse(data), "Unção", hinosIds, alocacoes).Value;
        if (confirmed)
        {
            escala.Confirmar(DateTimeOffset.UtcNow);
        }

        return escala;
    }

    private static ContextoAssistente Context(
        IReadOnlyList<EscalaDomingo> escalas,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>>? indisponiveis = null,
        IReadOnlyList<RespostaVoluntario>? respostas = null) =>
        new(
            DadosIniciais.Hinos(),
            DadosIniciais.Musicos(),
            escalas,
            indisponiveis ?? new Dictionary<int, IReadOnlySet<DateOnly>>(),
            respostas ?? [],
            new DateOnly(2026, 12, 17));

    [Fact]
    public void SuggestSubstitute_SugereOOutroTecladistaQuandoOEscaladoRecusa()
    {
        var contexto = Context(
            [Plan("2026-12-20", [3, 1], Team)],
            respostas:
            [
                new RespostaVoluntario(
                    new DateOnly(2026, 12, 20), 3, Instrumento.Teclado,
                    StatusResposta.Cannot),
            ]);

        var sugestao = SugestorSubstituto.Sugerir(
            contexto, new DateOnly(2026, 12, 20), Instrumento.Teclado);
        Assert.Equal("Samuel", sugestao?.Name);
    }

    [Fact]
    public void SuggestSubstitute_NaoSugereQuemJaEstaEmOutraFuncaoNoDomingo()
    {
        var contexto = Context([Plan("2026-12-20", [3, 1], Team)]);
        // Guilherme (8) está na guitarra; para bateria resta Heitor.
        var sugestao = SugestorSubstituto.Sugerir(
            contexto, new DateOnly(2026, 12, 20), Instrumento.Bateria);
        Assert.Equal("Heitor", sugestao?.Name);
    }

    [Fact]
    public void DetectProblems_DetectaIndisponivelEscaladoEOfereceConserto()
    {
        var indisponiveis = new Dictionary<int, IReadOnlySet<DateOnly>>
        {
            [3] = new HashSet<DateOnly> { new(2026, 12, 20) },
        };
        var contexto = Context([Plan("2026-12-20", [3, 1], Team)], indisponiveis);

        var problemas = DetectorProblemas.Detectar(contexto);
        var found = problemas.SingleOrDefault(
            problema => problema.Kind == TiposProblema.IndisponivelEscalado);
        Assert.NotNull(found);
        Assert.Contains("Samuel", found.Correcao?.Rotulo);
    }

    [Fact]
    public void DetectProblems_DetectaHinoSemTomEDomingoProximoSemConfirmar()
    {
        var contexto = Context([Plan("2026-12-20", [3, 2], Team)]);

        var problemas = DetectorProblemas.Detectar(contexto);
        Assert.Contains(problemas, problema => problema.Kind == TiposProblema.HinoSemTom);
        Assert.Contains(problemas, problema => problema.Kind == TiposProblema.ProximoSemConfirmar);
    }

    [Fact]
    public void DetectProblems_DetectaRepeticaoEmDomingosSeguidosESobrecarga()
    {
        var escalas = new[]
        {
            Plan("2026-12-20", [3, 1], Team),
            Plan("2026-12-27", [3, 2], Team),
            Plan("2027-01-03", [1, 2], Team),
            Plan("2027-01-10", [1, 3], Team),
        };

        var problemas = DetectorProblemas.Detectar(Context(escalas));
        Assert.Contains(problemas, problema => problema.Kind == TiposProblema.HinoRepetido);
        Assert.Contains(problemas, problema => problema.Kind == TiposProblema.MusicoSobrecarregado);
    }

    [Fact]
    public void ExplainPlan_ExplicaAEscolhaDoHinoCitandoAPalavraDoLider()
    {
        var contexto = Context([Plan("2026-12-20", [3, 1], Team)]);

        var linhas = ExplicadorEscala.ExplicarEscala(contexto, new DateOnly(2026, 12, 20));
        Assert.Contains("Na unção de Deus", linhas[0]);
        Assert.Contains("Unção", linhas[0]);
    }

    [Fact]
    public void AskAssistant_RespondeQuemEstaSobrecarregado()
    {
        var contexto = Context(
        [
            Plan("2026-12-20", [3, 1], Team),
            Plan("2026-12-27", [1, 2], Team),
        ]);

        var answer = PerguntasAssistente.Resposta(contexto, "Quem está sobrecarregado?");
        Assert.Contains("domingo", answer);
    }

    [Fact]
    public void WhatsAppSummary_TrazHinosComTonsEEquipe()
    {
        var contexto = Context([Plan("2026-12-20", [3, 1], Team, confirmed: true)]);

        var texto = ConstrutorResumoWhatsApp.Construir(contexto, new DateOnly(2026, 12, 20));
        Assert.Contains("Na unção de Deus — tom F", texto);
        Assert.Contains("Ele é exaltado — tom G", texto);
        Assert.Contains("Teclado: André", texto);
    }
}
