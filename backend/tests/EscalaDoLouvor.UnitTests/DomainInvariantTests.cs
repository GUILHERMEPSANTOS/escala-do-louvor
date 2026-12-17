using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Invariantes do domínio rico e comportamento do Result Pattern:
/// domingo com exatamente 2 hinos, ninguém em duas funções, snapshot ao
/// confirmar e erros estruturados de sucesso/falha.
/// </summary>
public sealed class DomainInvariantTests
{
    private static readonly DateOnly Sunday = new(2026, 12, 20);

    [Fact]
    public void SundayPlan_DataQueNaoEDomingoEFalhaDeValidacao()
    {
        var result = EscalaDomingo.CriarRascunho(
            new DateOnly(2026, 12, 21), "Poder", [1, 2],
            new Dictionary<Instrumento, int>());
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public void SundayPlan_UmHinoSoEFalhaComMensagemOriginal()
    {
        var result = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [1], new Dictionary<Instrumento, int>());
        Assert.True(result.IsFailure);
        Assert.Equal(
            "O campo \"hinosIds\" deve ter exatamente 2 hinos.", result.Error!.Message);
    }

    [Fact]
    public void SundayPlan_DoisHinosIguaisEFalhaComMensagemOriginal()
    {
        var result = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [2, 2], new Dictionary<Instrumento, int>());
        Assert.True(result.IsFailure);
        Assert.Equal(
            "Escolha 2 hinos diferentes para o domingo.", result.Error!.Message);
    }

    [Fact]
    public void SundayPlan_MesmaPessoaEmDuasFuncoesEFalhaComMensagemOriginal()
    {
        var result = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [1, 2],
            new Dictionary<Instrumento, int>
            {
                [Instrumento.Bateria] = 8,
                [Instrumento.Guitarra] = 8,
            });
        Assert.True(result.IsFailure);
        Assert.Equal(
            "A mesma pessoa não pode ocupar duas funções no mesmo domingo.",
            result.Error!.Message);
    }

    [Fact]
    public void SundayPlan_ConfirmarGeraSnapshotEProtegeDeRegeneracao()
    {
        var plan = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [3, 2],
            new Dictionary<Instrumento, int> { [Instrumento.Violao] = 1 }).Value;
        var confirmedAt = new DateTimeOffset(2026, 12, 17, 15, 47, 0, TimeSpan.Zero);
        plan.Confirmar(confirmedAt);

        Assert.True(plan.EstaConfirmada);
        Assert.NotNull(plan.Confirmacao);
        Assert.Equal(confirmedAt, plan.Confirmacao.ConfirmadoEmUtc);
        Assert.Equal("Poder", plan.Confirmacao.PalavraDoLider);
        Assert.Equal([3, 2], plan.Confirmacao.HinosIds);
        Assert.Equal(1, plan.Confirmacao.Alocacoes["Violão"]);

        plan.ReabrirRascunho();
        Assert.False(plan.EstaConfirmada);
        Assert.Null(plan.Confirmacao);
    }

    [Fact]
    public void Hymn_TituloVazioEFalhaDeValidacao()
    {
        var result = Hino.Create(" ", "G", "F", string.Empty, []);
        Assert.True(result.IsFailure);
        Assert.Equal("O campo \"title\" é obrigatório.", result.Error!.Message);
    }

    [Fact]
    public void Musician_SemFuncaoEFalhaComMensagemOriginal()
    {
        var result = Musico.Create("Alguém", []);
        Assert.True(result.IsFailure);
        Assert.Equal(
            "Informe pelo menos uma função (instrumento ou voz).",
            result.Error!.Message);
    }

    [Fact]
    public void Musician_FuncoesDuplicadasSaoRemovidasMantendoAOrdem()
    {
        var musico = Musico.Create(
            "Guilherme",
            [Instrumento.Bateria, Instrumento.Guitarra, Instrumento.Bateria]).Value;
        Assert.Equal([Instrumento.Bateria, Instrumento.Guitarra], musico.Instrumentos);
    }

    [Fact]
    public void PickHymns_RepertorioComMenosDe2HinosEFalhaComMensagemOriginal()
    {
        var result = GeradorEscala.PickHymns(
            [DadosIniciais.Hinos()[0]], new Dictionary<int, UsoHino>(), "Poder");
        Assert.True(result.IsFailure);
        Assert.Equal(
            "São necessários pelo menos 2 hinos no repertório.",
            result.Error!.Message);
    }

    [Fact]
    public void Result_SucessoExpoeValorEFalhaExpoeErro()
    {
        var success = Result.Success(42);
        Assert.True(success.IsSuccess);
        Assert.Equal(42, success.Value);
        Assert.Null(success.Error);

        var failure = Result.Failure<int>(
            Error.Conflict("hino.in_use", "Este hino já está em alguma escala."));
        Assert.True(failure.IsFailure);
        Assert.Equal(ErrorType.Conflict, failure.Error!.Type);
        Assert.Equal("hino.in_use", failure.Error.Code);
        Assert.Throws<InvalidOperationException>(() => failure.Value);
    }

    [Fact]
    public void ScheduleUsage_ContadoresDerivamDasEscalas()
    {
        var escalas = GeradorEscala.Generate(
            new EntradaGeracaoEscala(
                DadosIniciais.Hinos(),
                DadosIniciais.Musicos(),
                [],
                new Dictionary<int, IReadOnlySet<DateOnly>>(),
                new Dictionary<int, UsoHino>(),
                new Dictionary<int, UsoMusico>()),
            CalendarioEscala.SundaysOfQuarter(Sunday),
            "Poder").Value;

        var hymnUsage = UsoEscala.HymnUsageFrom(escalas);
        Assert.Equal(26, hymnUsage.Values.Sum(uso => uso.VezesUsado));
        Assert.Equal(escalas[^1].Date, hymnUsage[escalas[^1].HinosIds[0]].UltimaDataUso);

        var musicianUsage = UsoEscala.MusicianUsageFrom(escalas);
        Assert.Equal(13, musicianUsage[1].VezesEscalado); // Cora toca todo domingo
    }

    [Fact]
    public void ExcelRows_RepertorioEEquipeTrazemContadoresETons()
    {
        var hinos = DadosIniciais.Hinos();
        var musicos = DadosIniciais.Musicos();
        var hymnUsage = new Dictionary<int, UsoHino>
        {
            [3] = new(5, Sunday),
        };
        var musicianUsage = new Dictionary<int, UsoMusico>
        {
            [8] = new(4, Sunday),
        };

        var repertorio = LinhasExcel.Repertorio(hinos, hymnUsage);
        Assert.Equal(
            ["Hino", "Tom da equipe", "Tom de referência", "Palavras-chave", "Vezes cantado"],
            repertorio[0]);
        Assert.Equal("a definir", repertorio[2][1]); // Vem cantar louvores
        Assert.Equal("5", repertorio[3][4]); // Na unção de Deus

        var equipe = LinhasExcel.Equipe(musicos, musicianUsage);
        var guilherme = equipe.Single(row => row[0] == "Guilherme");
        Assert.Equal("Bateria, Guitarra", guilherme[1]);
        Assert.Equal("4", guilherme[2]);
    }
}
