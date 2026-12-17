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
        string field,
        int maxLength)
    {
        return ruleBuilder
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage($"O campo \"{field}\" é obrigatório.")
            .Must(value => value is null || value.Length <= maxLength)
            .WithMessage($"O campo \"{field}\" excede {maxLength} caracteres.");
    }

    public static IRuleBuilderOptions<T, string?> OptionalString<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string field,
        int maxLength = 20000)
    {
        return ruleBuilder
            .Must(value => value is null || value.Length <= maxLength)
            .WithMessage($"O campo \"{field}\" excede {maxLength} caracteres.");
    }

    public static IRuleBuilderOptions<T, IReadOnlyList<string>?> StringArray<T>(
        this IRuleBuilder<T, IReadOnlyList<string>?> ruleBuilder,
        string field,
        int maxItems = 50)
    {
        return ruleBuilder
            .Must(values => values is null || values.Count <= maxItems)
            .WithMessage($"O campo \"{field}\" deve ser uma lista de textos.")
            .Must(values => values is null
                || values.All(value => !string.IsNullOrWhiteSpace(value)))
            .WithMessage($"O campo \"{field}\" deve conter apenas textos válidos.");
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
    public static string Aparado(string? value) => value?.Trim() ?? string.Empty;

    /// <summary>Texto opcional sem trim; ausente vira vazio.</summary>
    public static string Optional(string? value) => value ?? string.Empty;

    /// <summary>Lista de textos com itens aparados; ausente vira lista vazia.</summary>
    public static IReadOnlyList<string> ItensAparados(IReadOnlyList<string>? values) =>
        values is null
            ? []
            : values.Select(value => value.Trim()).ToList();

    /// <summary>
    /// Valida e converte as funções informadas: cada uma precisa ser uma
    /// função conhecida; duplicatas são removidas mantendo a ordem.
    /// </summary>
    public static Result<IReadOnlyList<Instrumento>> ConverterInstrumentos(
        IReadOnlyList<string>? values)
    {
        var instruments = new List<Instrumento>();
        foreach (var value in ItensAparados(values))
        {
            if (!Instrumentos.TryParse(value, out var instrumento))
            {
                return Result.Failure<IReadOnlyList<Instrumento>>(Error.Validation(
                    "musico.invalid_instrument",
                    $"Função inválida: \"{value}\"."));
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
    public static Result<DateOnly> ConverterDataIso(string? value, string field)
    {
        if (value is null || !IsoDateRegex().IsMatch(value))
        {
            return Result.Failure<DateOnly>(AppErrors.FormatoDataIsoInvalido(field));
        }

        return DateOnly.TryParseExact(
                value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var date)
            ? Result.Success(date)
            : Result.Failure<DateOnly>(AppErrors.DataIsoInvalida(field));
    }

    /// <summary>Lê um identificador de rota (inteiro positivo).</summary>
    public static Result<int> ConverterId(string? raw, Error invalidError)
    {
        return int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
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
