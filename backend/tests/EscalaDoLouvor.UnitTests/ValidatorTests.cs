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
        var validator = new HymnRequestValidator();
        var result = validator.Validate(new HymnRequestDto(null, null, null, null, null))
            .ToResult();
        Assert.True(result.IsFailure);
        Assert.Equal("O campo \"title\" é obrigatório.", result.Error!.Message);
    }

    [Fact]
    public void HymnValidator_TituloLongoDemaisUsaMensagemOriginal()
    {
        var validator = new HymnRequestValidator();
        var result = validator.Validate(new HymnRequestDto(
                new string('a', 161), null, null, null, null))
            .ToResult();
        Assert.True(result.IsFailure);
        Assert.Equal("O campo \"title\" excede 160 caracteres.", result.Error!.Message);
    }

    [Fact]
    public void HymnValidator_PalavraChaveVaziaUsaMensagemOriginal()
    {
        var validator = new HymnRequestValidator();
        var result = validator.Validate(new HymnRequestDto(
                "Hino", null, null, null, ["fé", " "]))
            .ToResult();
        Assert.True(result.IsFailure);
        Assert.Equal(
            "O campo \"palavrasChave\" deve conter apenas textos válidos.",
            result.Error!.Message);
    }

    [Fact]
    public void GenerateValidator_ModoInvalidoUsaMensagemOriginal()
    {
        var validator = new GenerateRequestValidator();
        var result = validator.Validate(new GenerateRequestDto(
                "ano", null, null, null, string.Empty))
            .ToResult();
        Assert.True(result.IsFailure);
        Assert.Contains("mode", result.Error!.Message);
    }

    [Fact]
    public void ParseInstruments_FuncaoDesconhecidaUsaMensagemOriginal()
    {
        var result = InputRules.ConverterInstrumentos(["Flauta"]);
        Assert.True(result.IsFailure);
        Assert.Equal("Função inválida: \"Flauta\".", result.Error!.Message);
    }

    [Fact]
    public void ParseIsoDate_FormatoErradoUsaMensagemOriginal()
    {
        var result = InputRules.ConverterDataIso("20/12/2026", "date");
        Assert.True(result.IsFailure);
        Assert.Equal(
            "O campo \"date\" deve ser uma data no formato AAAA-MM-DD.",
            result.Error!.Message);
    }

    [Fact]
    public void ParseIsoDate_DataInexistenteUsaMensagemOriginal()
    {
        var result = InputRules.ConverterDataIso("2026-02-30", "date");
        Assert.True(result.IsFailure);
        Assert.Equal("O campo \"date\" não é uma data válida.", result.Error!.Message);
    }

    [Fact]
    public void AssistantValidator_PerguntaAusenteUsaMensagemOriginal()
    {
        var validator = new AssistantRequestValidator();
        var result = validator.Validate(new AssistantRequestDto("ask", null, null))
            .ToResult();
        Assert.True(result.IsFailure);
        Assert.Equal("O campo \"pergunta\" é obrigatório.", result.Error!.Message);
    }
}
