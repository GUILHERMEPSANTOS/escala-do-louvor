using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Porte dos testes de <c>tests/domain/schedule.test.ts</c> (datas, palavra
/// do líder, geração de escalas e linhas do Excel).
/// </summary>
public sealed class ScheduleGeneratorTests
{
    private static ScheduleGenerationInput BaseInput(
        IReadOnlyList<SundayPlan>? existingPlans = null,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>>? unavailable = null) =>
        new(
            SeedData.Hymns(),
            SeedData.Musicians(),
            existingPlans ?? [],
            unavailable ?? new Dictionary<int, IReadOnlySet<DateOnly>>(),
            new Dictionary<int, HymnUsage>(),
            new Dictionary<int, MusicianUsage>());

    [Fact]
    public void SundayOfWeek_AjustaDataQualquerParaODomingoDaSemana()
    {
        Assert.Equal(
            new DateOnly(2026, 12, 20),
            ScheduleCalendar.SundayOfWeek(new DateOnly(2026, 12, 23)));
        Assert.Equal(
            new DateOnly(2026, 12, 20),
            ScheduleCalendar.SundayOfWeek(new DateOnly(2026, 12, 20)));
    }

    [Fact]
    public void SundaysOfQuarter_Tem13Domingos()
    {
        var sundays = ScheduleCalendar.SundaysOfQuarter(new DateOnly(2026, 12, 20));
        Assert.Equal(13, sundays.Count);
        Assert.Equal(new DateOnly(2026, 12, 20), sundays[0]);
        Assert.Equal(new DateOnly(2027, 3, 14), sundays[12]);
    }

    [Fact]
    public void SundaysOfMonth_MesAtualMontaSoOsDomingosRestantes()
    {
        var sundays = ScheduleCalendar.SundaysOfMonth(2026, 12, new DateOnly(2026, 12, 17));
        Assert.Equal(
            [new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 27)],
            sundays);
    }

    [Fact]
    public void LeaderMatchScore_PoderCasaComNaUncaoDeDeus()
    {
        var hymns = SeedData.Hymns();
        var naUncao = hymns.Single(hymn => hymn.Id == 3);
        var eleExaltado = hymns.Single(hymn => hymn.Id == 1);
        Assert.Equal(1, LeaderWordMatcher.Score(naUncao, "Poder"));
        Assert.Equal(0, LeaderWordMatcher.Score(eleExaltado, "Poder"));
    }

    [Fact]
    public void PickHymns_ComAPalavraPoderOPrimeiroHinoENaUncaoDeDeus()
    {
        var usage = SeedData.Hymns().ToDictionary(hymn => hymn.Id, _ => HymnUsage.Empty);
        var picked = ScheduleGenerator.PickHymns(SeedData.Hymns(), usage, "Poder");
        Assert.True(picked.IsSuccess);
        Assert.Equal(3, picked.Value[0]);
    }

    [Fact]
    public void Generate_Domingo20DeDezembroComPoderTrazNaUncaoDeDeusEVemCantarLouvores()
    {
        var result = ScheduleGenerator.Generate(
            BaseInput(),
            ScheduleCalendar.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(2026, 12, 20), result.Value[0].Date);
        Assert.Equal([3, 2], result.Value[0].HymnIds);
    }

    [Fact]
    public void Generate_EquilibraOUsoDos3HinosNoTrimestreComOHinoDoLiderAFrente()
    {
        var result = ScheduleGenerator.Generate(
            BaseInput(),
            ScheduleCalendar.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);

        var counts = new Dictionary<int, int>();
        foreach (var plan in result.Value)
        {
            foreach (var hymnId in plan.HymnIds)
            {
                counts[hymnId] = counts.GetValueOrDefault(hymnId) + 1;
            }
        }

        // 26 espaços: ninguém fica para trás nem domina o trimestre.
        Assert.True(counts.Values.Max() - counts.Values.Min() <= 2);
        // Na unção de Deus (id 3) casa com "Poder" e é o mais cantado.
        Assert.Equal(counts.Values.Max(), counts[3]);
    }

    [Fact]
    public void Generate_NinguemOcupaDuasFuncoesNoMesmoDomingo()
    {
        var result = ScheduleGenerator.Generate(
            BaseInput(),
            ScheduleCalendar.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);

        foreach (var plan in result.Value)
        {
            var assigned = plan.AssignmentsByInstrument().Values.ToList();
            Assert.Equal(assigned.Count, assigned.Distinct().Count());
        }
    }

    [Fact]
    public void Generate_RodizioAlternaQuemTemSubstituto()
    {
        var result = ScheduleGenerator.Generate(
            BaseInput(),
            ScheduleCalendar.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);

        var keyboards = result.Value.Select(plan => plan.MusicianFor(Instrument.Teclado));
        Assert.Contains(2, keyboards); // Samuel
        Assert.Contains(3, keyboards); // André
    }

    [Fact]
    public void Generate_IndisponivelFicaForaDaEscala()
    {
        var unavailable = new Dictionary<int, IReadOnlySet<DateOnly>>
        {
            [2] = new HashSet<DateOnly> { new(2026, 12, 20) }, // Samuel fora em 20/12
        };
        var result = ScheduleGenerator.Generate(
            BaseInput(unavailable: unavailable),
            [new DateOnly(2026, 12, 20)],
            "Poder");
        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value[0].MusicianFor(Instrument.Teclado)); // André entra
    }

    [Fact]
    public void Generate_RemontarPreservaODomingoConfirmado()
    {
        var confirmed = SundayPlan.CreateDraft(
            new DateOnly(2026, 12, 20),
            "Poder",
            [3, 2],
            new Dictionary<Instrument, int>
            {
                [Instrument.Violao] = 1,
                [Instrument.Guitarra] = 8,
            }).Value;
        confirmed.Confirm(DateTimeOffset.UtcNow);

        var result = ScheduleGenerator.Generate(
            BaseInput(existingPlans: [confirmed]),
            ScheduleCalendar.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Unção");
        Assert.True(result.IsSuccess);
        Assert.Same(confirmed, result.Value[0]);
        Assert.Equal("Unção", result.Value[1].LeaderWords);
    }

    [Fact]
    public void ExcelRows_LinhasDaAbaEscalaTrazemHinosTonsEEquipe()
    {
        var plans = ScheduleGenerator.Generate(
            BaseInput(), [new DateOnly(2026, 12, 20)], "Poder").Value;
        var rows = ExcelRows.Escala(plans, SeedData.Hymns(), SeedData.Musicians());
        Assert.Contains("Hino 1", rows[0]);
        Assert.Equal("Na unção de Deus (tom F)", rows[1][3]);
        Assert.Equal("Vem cantar louvores (tom a definir)", rows[1][4]);
        Assert.Contains("Cora", rows[1]);
        Assert.Contains("Guilherme", rows[1]);
    }
}
