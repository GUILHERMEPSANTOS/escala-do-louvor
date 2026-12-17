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
    public void DomingoDaSemana_AjustaDataQualquerParaODomingoDaSemana()
    {
        Assert.Equal(
            new DateOnly(2026, 12, 20),
            CalendarioEscala.DomingoDaSemana(new DateOnly(2026, 12, 23)));
        Assert.Equal(
            new DateOnly(2026, 12, 20),
            CalendarioEscala.DomingoDaSemana(new DateOnly(2026, 12, 20)));
    }

    [Fact]
    public void DomingosDoTrimestre_Tem13Domingos()
    {
        var domingos = CalendarioEscala.DomingosDoTrimestre(new DateOnly(2026, 12, 20));
        Assert.Equal(13, domingos.Count);
        Assert.Equal(new DateOnly(2026, 12, 20), domingos[0]);
        Assert.Equal(new DateOnly(2027, 3, 14), domingos[12]);
    }

    [Fact]
    public void DomingosDoMes_MesAtualMontaSoOsDomingosRestantes()
    {
        var domingos = CalendarioEscala.DomingosDoMes(2026, 12, new DateOnly(2026, 12, 17));
        Assert.Equal(
            [new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 27)],
            domingos);
    }

    [Fact]
    public void LeaderMatchScore_PoderCasaComNaUncaoDeDeus()
    {
        var hinos = DadosIniciais.Hinos();
        var naUncao = hinos.Single(hino => hino.Id == 3);
        var eleExaltado = hinos.Single(hino => hino.Id == 1);
        Assert.Equal(1, CombinadorPalavraDoLider.Pontuar(naUncao, "Poder"));
        Assert.Equal(0, CombinadorPalavraDoLider.Pontuar(eleExaltado, "Poder"));
    }

    [Fact]
    public void EscolherHinos_ComAPalavraPoderOPrimeiroHinoENaUncaoDeDeus()
    {
        var uso = DadosIniciais.Hinos().ToDictionary(hino => hino.Id, _ => UsoHino.Empty);
        var escolhidos = GeradorEscala.EscolherHinos(DadosIniciais.Hinos(), uso, "Poder");
        Assert.True(escolhidos.IsSuccess);
        Assert.Equal(3, escolhidos.Value[0]);
    }

    [Fact]
    public void Generate_Domingo20DeDezembroComPoderTrazNaUncaoDeDeusEVemCantarLouvores()
    {
        var resultado = GeradorEscala.Gerar(
            BaseInput(),
            CalendarioEscala.DomingosDoTrimestre(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(resultado.IsSuccess);
        Assert.Equal(new DateOnly(2026, 12, 20), resultado.Value[0].Date);
        Assert.Equal([3, 2], resultado.Value[0].HinosIds);
    }

    [Fact]
    public void Generate_EquilibraOUsoDos3HinosNoTrimestreComOHinoDoLiderAFrente()
    {
        var resultado = GeradorEscala.Gerar(
            BaseInput(),
            CalendarioEscala.DomingosDoTrimestre(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(resultado.IsSuccess);

        var counts = new Dictionary<int, int>();
        foreach (var escala in resultado.Value)
        {
            foreach (var hinoId in escala.HinosIds)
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
        var resultado = GeradorEscala.Gerar(
            BaseInput(),
            CalendarioEscala.DomingosDoTrimestre(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(resultado.IsSuccess);

        foreach (var escala in resultado.Value)
        {
            var assigned = escala.AlocacoesPorInstrumento().Values.ToList();
            Assert.Equal(assigned.Count, assigned.Distinct().Count());
        }
    }

    [Fact]
    public void Generate_RodizioAlternaQuemTemSubstituto()
    {
        var resultado = GeradorEscala.Gerar(
            BaseInput(),
            CalendarioEscala.DomingosDoTrimestre(new DateOnly(2026, 12, 20)),
            "Poder");
        Assert.True(resultado.IsSuccess);

        var keyboards = resultado.Value.Select(escala => escala.MusicoPara(Instrumento.Teclado));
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
        var resultado = GeradorEscala.Gerar(
            BaseInput(indisponiveis: indisponiveis),
            [new DateOnly(2026, 12, 20)],
            "Poder");
        Assert.True(resultado.IsSuccess);
        Assert.Equal(3, resultado.Value[0].MusicoPara(Instrumento.Teclado)); // André entra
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

        var resultado = GeradorEscala.Gerar(
            BaseInput(existingPlans: [confirmed]),
            CalendarioEscala.DomingosDoTrimestre(new DateOnly(2026, 12, 20)),
            "Unção");
        Assert.True(resultado.IsSuccess);
        Assert.Same(confirmed, resultado.Value[0]);
        Assert.Equal("Unção", resultado.Value[1].PalavraDoLider);
    }

    [Fact]
    public void ExcelRows_LinhasDaAbaEscalaTrazemHinosTonsEEquipe()
    {
        var escalas = GeradorEscala.Gerar(
            BaseInput(), [new DateOnly(2026, 12, 20)], "Poder").Value;
        var rows = LinhasExcel.Escala(escalas, DadosIniciais.Hinos(), DadosIniciais.Musicos());
        Assert.Contains("Hino 1", rows[0]);
        Assert.Equal("Na unção de Deus (tom F)", rows[1][3]);
        Assert.Equal("Vem cantar louvores (tom a definir)", rows[1][4]);
        Assert.Contains("Cora", rows[1]);
        Assert.Contains("Guilherme", rows[1]);
    }
}
