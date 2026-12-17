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
        var result = SundayPlan.CreateDraft(
            new DateOnly(2026, 12, 21), "Poder", [1, 2],
            new Dictionary<Instrument, int>());
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public void SundayPlan_UmHinoSoEFalhaComMensagemOriginal()
    {
        var result = SundayPlan.CreateDraft(
            Sunday, "Poder", [1], new Dictionary<Instrument, int>());
        Assert.True(result.IsFailure);
        Assert.Equal(
            "O campo \"hymnIds\" deve ter exatamente 2 hinos.", result.Error!.Message);
    }

    [Fact]
    public void SundayPlan_DoisHinosIguaisEFalhaComMensagemOriginal()
    {
        var result = SundayPlan.CreateDraft(
            Sunday, "Poder", [2, 2], new Dictionary<Instrument, int>());
        Assert.True(result.IsFailure);
        Assert.Equal(
            "Escolha 2 hinos diferentes para o domingo.", result.Error!.Message);
    }

    [Fact]
    public void SundayPlan_MesmaPessoaEmDuasFuncoesEFalhaComMensagemOriginal()
    {
        var result = SundayPlan.CreateDraft(
            Sunday, "Poder", [1, 2],
            new Dictionary<Instrument, int>
            {
                [Instrument.Bateria] = 8,
                [Instrument.Guitarra] = 8,
            });
        Assert.True(result.IsFailure);
        Assert.Equal(
            "A mesma pessoa não pode ocupar duas funções no mesmo domingo.",
            result.Error!.Message);
    }

    [Fact]
    public void SundayPlan_ConfirmarGeraSnapshotEProtegeDeRegeneracao()
    {
        var plan = SundayPlan.CreateDraft(
            Sunday, "Poder", [3, 2],
            new Dictionary<Instrument, int> { [Instrument.Violao] = 1 }).Value;
        var confirmedAt = new DateTimeOffset(2026, 12, 17, 15, 47, 0, TimeSpan.Zero);
        plan.Confirm(confirmedAt);

        Assert.True(plan.IsConfirmed);
        Assert.NotNull(plan.Confirmation);
        Assert.Equal(confirmedAt, plan.Confirmation.ConfirmedAtUtc);
        Assert.Equal("Poder", plan.Confirmation.LeaderWords);
        Assert.Equal([3, 2], plan.Confirmation.HymnIds);
        Assert.Equal(1, plan.Confirmation.Assignments["Violão"]);

        plan.ReopenDraft();
        Assert.False(plan.IsConfirmed);
        Assert.Null(plan.Confirmation);
    }

    [Fact]
    public void Hymn_TituloVazioEFalhaDeValidacao()
    {
        var result = Hymn.Create(" ", "G", "F", string.Empty, []);
        Assert.True(result.IsFailure);
        Assert.Equal("O campo \"title\" é obrigatório.", result.Error!.Message);
    }

    [Fact]
    public void Musician_SemFuncaoEFalhaComMensagemOriginal()
    {
        var result = Musician.Create("Alguém", []);
        Assert.True(result.IsFailure);
        Assert.Equal(
            "Informe pelo menos uma função (instrumento ou voz).",
            result.Error!.Message);
    }

    [Fact]
    public void Musician_FuncoesDuplicadasSaoRemovidasMantendoAOrdem()
    {
        var musician = Musician.Create(
            "Guilherme",
            [Instrument.Bateria, Instrument.Guitarra, Instrument.Bateria]).Value;
        Assert.Equal([Instrument.Bateria, Instrument.Guitarra], musician.Instruments);
    }

    [Fact]
    public void PickHymns_RepertorioComMenosDe2HinosEFalhaComMensagemOriginal()
    {
        var result = ScheduleGenerator.PickHymns(
            [SeedData.Hymns()[0]], new Dictionary<int, HymnUsage>(), "Poder");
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
            Error.Conflict("hymn.in_use", "Este hino já está em alguma escala."));
        Assert.True(failure.IsFailure);
        Assert.Equal(ErrorType.Conflict, failure.Error!.Type);
        Assert.Equal("hymn.in_use", failure.Error.Code);
        Assert.Throws<InvalidOperationException>(() => failure.Value);
    }

    [Fact]
    public void ScheduleUsage_ContadoresDerivamDasEscalas()
    {
        var plans = ScheduleGenerator.Generate(
            new ScheduleGenerationInput(
                SeedData.Hymns(),
                SeedData.Musicians(),
                [],
                new Dictionary<int, IReadOnlySet<DateOnly>>(),
                new Dictionary<int, HymnUsage>(),
                new Dictionary<int, MusicianUsage>()),
            ScheduleCalendar.SundaysOfQuarter(Sunday),
            "Poder").Value;

        var hymnUsage = ScheduleUsage.HymnUsageFrom(plans);
        Assert.Equal(26, hymnUsage.Values.Sum(usage => usage.TimesUsed));
        Assert.Equal(plans[^1].Date, hymnUsage[plans[^1].HymnIds[0]].LastUsedDate);

        var musicianUsage = ScheduleUsage.MusicianUsageFrom(plans);
        Assert.Equal(13, musicianUsage[1].TimesScheduled); // Cora toca todo domingo
    }

    [Fact]
    public void ExcelRows_RepertorioEEquipeTrazemContadoresETons()
    {
        var hymns = SeedData.Hymns();
        var musicians = SeedData.Musicians();
        var hymnUsage = new Dictionary<int, HymnUsage>
        {
            [3] = new(5, Sunday),
        };
        var musicianUsage = new Dictionary<int, MusicianUsage>
        {
            [8] = new(4, Sunday),
        };

        var repertorio = ExcelRows.Repertorio(hymns, hymnUsage);
        Assert.Equal(
            ["Hino", "Tom da equipe", "Tom de referência", "Palavras-chave", "Vezes cantado"],
            repertorio[0]);
        Assert.Equal("a definir", repertorio[2][1]); // Vem cantar louvores
        Assert.Equal("5", repertorio[3][4]); // Na unção de Deus

        var equipe = ExcelRows.Equipe(musicians, musicianUsage);
        var guilherme = equipe.Single(row => row[0] == "Guilherme");
        Assert.Equal("Bateria, Guitarra", guilherme[1]);
        Assert.Equal("4", guilherme[2]);
    }
}
