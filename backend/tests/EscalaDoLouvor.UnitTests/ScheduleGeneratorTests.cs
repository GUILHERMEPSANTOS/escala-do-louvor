using EscalaDoLouvor.Domain;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Porte dos testes de <c>tests/domain/schedule.test.ts</c> (datas, palavra
/// do líder, geração de escalas e linhas do Excel).
/// </summary>
public sealed class ScheduleGeneratorTests
{
    private static EntradaGeracaoEscala BaseInput(
        IReadOnlyList<EscalaDomingo>? existingPlans = null,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>>? indisponiveis = null) =>
        new(
            DadosIniciais.Hinos(),
            DadosIniciais.Musicos(),
            existingPlans ?? [],
            indisponiveis ?? new Dictionary<int, IReadOnlySet<DateOnly>>(),
            new Dictionary<int, UsoHino>(),
            new Dictionary<int, UsoMusico>());

    [Fact]
    public void SundayOfWeek_AjustaDataQualquerParaODomingoDaSemana()
    {
        Assert.Equal(
            new DateOnly(2026, 12, 20),
            CalendarioEscala.SundayOfWeek(new DateOnly(2026, 12, 23)));
        Assert.Equal(
            new DateOnly(2026, 12, 20),
            CalendarioEscala.SundayOfWeek(new DateOnly(2026, 12, 20)));
    }

    [Fact]
    public void SundaysOfQuarter_Tem13Domingos()
    {
        var sundays = CalendarioEscala.SundaysOfQuarter(new DateOnly(2026, 12, 20));
        Assert.Equal(13, sundays.Count);
        Assert.Equal(new DateOnly(2026, 12, 20), sundays[0]);
        Assert.Equal(new DateOnly(2027, 3, 14), sundays[12]);
    }

    [Fact]
    public void SundaysOfMonth_MesAtualMontaSoOsDomingosRestantes()
    {
        var sundays = CalendarioEscala.SundaysOfMonth(2026, 12, new DateOnly(2026, 12, 17));
        Assert.Equal(
            [new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 27)],
            sundays);
    }

    [Fact]
    public void LeaderMatchScore_PoderCasaComNaUncaoDeDeus()
    {
        var hinos = DadosIniciais.Hinos();
        var naUncao = hinos.Single(hino => hino.Id == 3);
        var eleExaltado = hinos.Single(hino => hino.Id == 1);
        Assert.Equal(1, CombinadorPalavraDoLider.Score(naUncao, "Poder"));
        Assert.Equal(0, CombinadorPalavraDoLider.Score(eleExaltado, "Poder"));
    }

    [Fact]
    public void PickHymns_ComAPalavraPoderOPrimeiroHinoENaUncaoDeDeus()
    {
        var uso = DadosIniciais.Hinos().ToDictionary(hino => hino.Id, _ => UsoHino.Empty);
        var picked = GeradorEscala.PickHymns(DadosIniciais.Hinos(), uso, "Poder");
        Assert.True(picked.IsSuccess);
        Assert.Equal(3, picked.Value[0]);
    }

    [Fact]
    public void Generate_Domingo20DeDezembroComPoderTrazNaUncaoDeDeusEVemCantarLouvores()
    {
        var result = GeradorEscala.Generate(
            BaseInput(),
            CalendarioEscala.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(2026, 12, 20), result.Value[0].Date);
        Assert.Equal([3, 2], result.Value[0].HinosIds);
    }

    [Fact]
    public void Generate_EquilibraOUsoDos3HinosNoTrimestreComOHinoDoLiderAFrente()
    {
        var result = GeradorEscala.Generate(
            BaseInput(),
            CalendarioEscala.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);

        var counts = new Dictionary<int, int>();
        foreach (var plan in result.Value)
        {
            foreach (var hinoId in plan.HinosIds)
            {
                counts[hinoId] = counts.GetValueOrDefault(hinoId) + 1;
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
        var result = GeradorEscala.Generate(
            BaseInput(),
            CalendarioEscala.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);

        foreach (var plan in result.Value)
        {
            var assigned = plan.AlocacoesPorInstrumento().Values.ToList();
            Assert.Equal(assigned.Count, assigned.Distinct().Count());
        }
    }

    [Fact]
    public void Generate_RodizioAlternaQuemTemSubstituto()
    {
        var result = GeradorEscala.Generate(
            BaseInput(),
            CalendarioEscala.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(result.IsSuccess);

        var keyboards = result.Value.Select(plan => plan.MusicoPara(Instrumento.Teclado));
        Assert.Contains(2, keyboards); // Samuel
        Assert.Contains(3, keyboards); // André
    }

    [Fact]
    public void Generate_IndisponivelFicaForaDaEscala()
    {
        var indisponiveis = new Dictionary<int, IReadOnlySet<DateOnly>>
        {
            [2] = new HashSet<DateOnly> { new(2026, 12, 20) }, // Samuel fora em 20/12
        };
        var result = GeradorEscala.Generate(
            BaseInput(indisponiveis: indisponiveis),
            [new DateOnly(2026, 12, 20)],
            "Poder");
        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value[0].MusicoPara(Instrumento.Teclado)); // André entra
    }

    [Fact]
    public void Generate_RemontarPreservaODomingoConfirmado()
    {
        var confirmed = EscalaDomingo.CriarRascunho(
            new DateOnly(2026, 12, 20),
            "Poder",
            [3, 2],
            new Dictionary<Instrumento, int>
            {
                [Instrumento.Violao] = 1,
                [Instrumento.Guitarra] = 8,
            }).Value;
        confirmed.Confirmar(DateTimeOffset.UtcNow);

        var result = GeradorEscala.Generate(
            BaseInput(existingPlans: [confirmed]),
            CalendarioEscala.SundaysOfQuarter(new DateOnly(2026, 12, 20)),
            "Unção");
        Assert.True(result.IsSuccess);
        Assert.Same(confirmed, result.Value[0]);
        Assert.Equal("Unção", result.Value[1].PalavraDoLider);
    }

    [Fact]
    public void ExcelRows_LinhasDaAbaEscalaTrazemHinosTonsEEquipe()
    {
        var escalas = GeradorEscala.Generate(
            BaseInput(), [new DateOnly(2026, 12, 20)], "Poder").Value;
        var rows = LinhasExcel.Escala(escalas, DadosIniciais.Hinos(), DadosIniciais.Musicos());
        Assert.Contains("Hino 1", rows[0]);
        Assert.Equal("Na unção de Deus (tom F)", rows[1][3]);
        Assert.Equal("Vem cantar louvores (tom a definir)", rows[1][4]);
        Assert.Contains("Cora", rows[1]);
        Assert.Contains("Guilherme", rows[1]);
    }
}
