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
        var resultado = EscalaDomingo.CriarRascunho(
            new DateOnly(2026, 12, 21), "Poder", [1, 2],
            new Dictionary<Instrumento, int>());
        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorType.Validation, resultado.Error!.Type);
    }

    [Fact]
    public void SundayPlan_UmHinoSoEFalhaComMensagemOriginal()
    {
        var resultado = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [1], new Dictionary<Instrumento, int>());
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "O campo \"hinosIds\" deve ter exatamente 2 hinos.", resultado.Error!.Message);
    }

    [Fact]
    public void SundayPlan_DoisHinosIguaisEFalhaComMensagemOriginal()
    {
        var resultado = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [2, 2], new Dictionary<Instrumento, int>());
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "Escolha 2 hinos diferentes para o domingo.", resultado.Error!.Message);
    }

    [Fact]
    public void SundayPlan_MesmaPessoaEmDuasFuncoesEFalhaComMensagemOriginal()
    {
        var resultado = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [1, 2],
            new Dictionary<Instrumento, int>
            {
                [Instrumento.Bateria] = 8,
                [Instrumento.Guitarra] = 8,
            });
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "A mesma pessoa não pode ocupar duas funções no mesmo domingo.",
            resultado.Error!.Message);
    }

    [Fact]
    public void SundayPlan_ConfirmarGeraSnapshotEProtegeDeRegeneracao()
    {
        var escala = EscalaDomingo.CriarRascunho(
            Sunday, "Poder", [3, 2],
            new Dictionary<Instrumento, int> { [Instrumento.Violao] = 1 }).Value;
        var confirmedAt = new DateTimeOffset(2026, 12, 17, 15, 47, 0, TimeSpan.Zero);
        escala.Confirmar(confirmedAt);

        Assert.True(escala.EstaConfirmada);
        Assert.NotNull(escala.Confirmacao);
        Assert.Equal(confirmedAt, escala.Confirmacao.ConfirmadoEmUtc);
        Assert.Equal("Poder", escala.Confirmacao.PalavraDoLider);
        Assert.Equal([3, 2], escala.Confirmacao.HinosIds);
        Assert.Equal(1, escala.Confirmacao.Alocacoes["Violão"]);

        escala.ReabrirRascunho();
        Assert.False(escala.EstaConfirmada);
        Assert.Null(escala.Confirmacao);
    }

    [Fact]
    public void Hymn_TituloVazioEFalhaDeValidacao()
    {
        var resultado = Hino.Create(" ", "G", "F", string.Empty, []);
        Assert.True(resultado.IsFailure);
        Assert.Equal("O campo \"titulo\" é obrigatório.", resultado.Error!.Message);
    }

    [Fact]
    public void Musician_SemFuncaoEFalhaComMensagemOriginal()
    {
        var resultado = Musico.Create("Alguém", []);
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "Informe pelo menos uma função (instrumento ou voz).",
            resultado.Error!.Message);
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
        var resultado = GeradorEscala.PickHymns(
            [DadosIniciais.Hinos()[0]], new Dictionary<int, UsoHino>(), "Poder");
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "São necessários pelo menos 2 hinos no repertório.",
            resultado.Error!.Message);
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
