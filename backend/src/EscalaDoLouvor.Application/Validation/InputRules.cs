using System.Globalization;
using System.Text.RegularExpressions;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;
using FluentValidation.Results;

namespace EscalaDoLouvor.Application.Validation;

/// <summary>
/// Regras de entrada compartilhadas, com as mesmas mensagens em português
/// da API original (campo obrigatório, limite de caracteres, listas etc.).
/// </summary>
public static partial class InputRules
{
    public static IRuleBuilderOptions<T, string?> RequiredString<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string campo,
        int maxLength)
    {
        return ruleBuilder
            .Must(valor => !string.IsNullOrWhiteSpace(valor))
            .WithMessage($"O campo \"{campo}\" é obrigatório.")
            .Must(valor => valor is null || valor.Length <= maxLength)
            .WithMessage($"O campo \"{campo}\" excede {maxLength} caracteres.");
    }

    public static IRuleBuilderOptions<T, string?> OptionalString<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string campo,
        int maxLength = 20000)
    {
        return ruleBuilder
            .Must(valor => valor is null || valor.Length <= maxLength)
            .WithMessage($"O campo \"{campo}\" excede {maxLength} caracteres.");
    }

    public static IRuleBuilderOptions<T, IReadOnlyList<string>?> StringArray<T>(
        this IRuleBuilder<T, IReadOnlyList<string>?> ruleBuilder,
        string campo,
        int maxItems = 50)
    {
        return ruleBuilder
            .Must(valores => valores is null || valores.Count <= maxItems)
            .WithMessage($"O campo \"{campo}\" deve ser uma lista de textos.")
            .Must(valores => valores is null
                || valores.All(valor => !string.IsNullOrWhiteSpace(valor)))
            .WithMessage($"O campo \"{campo}\" deve conter apenas textos válidos.");
    }

    /// <summary>Converte o resultado do FluentValidation para o Result Pattern.</summary>
    public static Result ToResult(this ValidationResult validation)
    {
        if (validation.IsValid)
        {
            return Result.Success();
        }

        var errors = validation.Errors
            .GroupBy(failure => ToCamelCase(failure.PropertyName))
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray());
        return Result.Failure(Error.Validation(
            "validation.failed",
            validation.Errors[0].ErrorMessage,
            errors));
    }

    /// <summary>Texto obrigatório já aparado (trim), como na API original.</summary>
    public static string Aparado(string? valor) => valor?.Trim() ?? string.Empty;

    /// <summary>Texto opcional sem trim; ausente vira vazio.</summary>
    public static string Optional(string? valor) => valor ?? string.Empty;

    /// <summary>Lista de textos com itens aparados; ausente vira lista vazia.</summary>
    public static IReadOnlyList<string> ItensAparados(IReadOnlyList<string>? valores) =>
        valores is null
            ? []
            : valores.Select(valor => valor.Trim()).ToList();

    /// <summary>
    /// Valida e converte as funções informadas: cada uma precisa ser uma
    /// função conhecida; duplicatas são removidas mantendo a ordem.
    /// </summary>
    public static Result<IReadOnlyList<Instrumento>> ConverterInstrumentos(
        IReadOnlyList<string>? valores)
    {
        var instruments = new List<Instrumento>();
        foreach (var valor in ItensAparados(valores))
        {
            if (!Instrumentos.TryParse(valor, out var instrumento))
            {
                return Result.Failure<IReadOnlyList<Instrumento>>(Error.Validation(
                    "musico.invalid_instrument",
                    $"Função inválida: \"{valor}\"."));
            }

            if (!instruments.Contains(instrumento))
            {
                instruments.Add(instrumento);
            }
        }

        if (instruments.Count == 0)
        {
            return Result.Failure<IReadOnlyList<Instrumento>>(Error.Validation(
                "musico.instruments_required",
                "Informe pelo menos uma função (instrumento ou voz)."));
        }

        return Result.Success<IReadOnlyList<Instrumento>>(instruments);
    }

    /// <summary>Lê uma data ISO (AAAA-MM-DD) com as mensagens da API original.</summary>
    public static Result<DateOnly> ConverterDataIso(string? valor, string campo)
    {
        if (valor is null || !IsoDateRegex().IsMatch(valor))
        {
            return Result.Failure<DateOnly>(AppErrors.FormatoDataIsoInvalido(campo));
        }

        return DateOnly.TryParseExact(
                valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var data)
            ? Result.Success(data)
            : Result.Failure<DateOnly>(AppErrors.DataIsoInvalida(campo));
    }

    /// <summary>Lê um identificador de rota (inteiro positivo).</summary>
    public static Result<int> ConverterId(string? bruto, Error invalidError)
    {
        return int.TryParse(bruto, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            && id > 0
            ? Result.Success(id)
            : Result.Failure<int>(invalidError);
    }

    private static string ToCamelCase(string propertyName) =>
        propertyName.Length == 0
            ? propertyName
            : char.ToLowerInvariant(propertyName[0]) + propertyName[1..];

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex IsoDateRegex();
}
