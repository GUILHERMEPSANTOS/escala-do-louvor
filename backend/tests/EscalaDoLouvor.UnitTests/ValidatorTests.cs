using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Validation;

namespace EscalaDoLouvor.UnitTests;

/// <summary>
/// Validadores da camada de aplicação: as mensagens em português são as
/// mesmas da API original, campo a campo.
/// </summary>
public sealed class ValidatorTests
{
    [Fact]
    public void HymnValidator_TituloAusenteUsaMensagemOriginal()
    {
        var validator = new HinoRequestValidator();
        var resultado = validator.Validate(new HinoRequestDto(null, null, null, null, null))
            .ToResult();
        Assert.True(resultado.IsFailure);
        Assert.Equal("O campo \"titulo\" é obrigatório.", resultado.Error!.Message);
    }

    [Fact]
    public void HymnValidator_TituloLongoDemaisUsaMensagemOriginal()
    {
        var validator = new HinoRequestValidator();
        var resultado = validator.Validate(new HinoRequestDto(
                new string('a', 161), null, null, null, null))
            .ToResult();
        Assert.True(resultado.IsFailure);
        Assert.Equal("O campo \"titulo\" excede 160 caracteres.", resultado.Error!.Message);
    }

    [Fact]
    public void HymnValidator_PalavraChaveVaziaUsaMensagemOriginal()
    {
        var validator = new HinoRequestValidator();
        var resultado = validator.Validate(new HinoRequestDto(
                "Hino", null, null, null, ["fé", " "]))
            .ToResult();
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "O campo \"palavrasChave\" deve conter apenas textos válidos.",
            resultado.Error!.Message);
    }

    [Fact]
    public void GenerateValidator_ModoInvalidoUsaMensagemOriginal()
    {
        var validator = new GerarEscalasRequestValidator();
        var resultado = validator.Validate(new GerarEscalasRequestDto(
                "ano", null, null, null, string.Empty))
            .ToResult();
        Assert.True(resultado.IsFailure);
        Assert.Contains("modo", resultado.Error!.Message);
    }

    [Fact]
    public void ParseInstruments_FuncaoDesconhecidaUsaMensagemOriginal()
    {
        var resultado = InputRules.ConverterInstrumentos(["Flauta"]);
        Assert.True(resultado.IsFailure);
        Assert.Equal("Função inválida: \"Flauta\".", resultado.Error!.Message);
    }

    [Fact]
    public void ParseIsoDate_FormatoErradoUsaMensagemOriginal()
    {
        var resultado = InputRules.ConverterDataIso("20/12/2026", "data");
        Assert.True(resultado.IsFailure);
        Assert.Equal(
            "O campo \"data\" deve ser uma data no formato AAAA-MM-DD.",
            resultado.Error!.Message);
    }

    [Fact]
    public void ParseIsoDate_DataInexistenteUsaMensagemOriginal()
    {
        var resultado = InputRules.ConverterDataIso("2026-02-30", "data");
        Assert.True(resultado.IsFailure);
        Assert.Equal("O campo \"data\" não é uma data válida.", resultado.Error!.Message);
    }

    [Fact]
    public void AssistantValidator_PerguntaAusenteUsaMensagemOriginal()
    {
        var validator = new AssistenteRequestValidator();
        var resultado = validator.Validate(new AssistenteRequestDto("ask", null, null))
            .ToResult();
        Assert.True(resultado.IsFailure);
        Assert.Equal("O campo \"pergunta\" é obrigatório.", resultado.Error!.Message);
    }
}
