namespace EscalaDoLouvor.Domain.Common;

/// <summary>Classificação do erro de negócio; a API traduz cada tipo para um status HTTP.</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Failure,
}

/// <summary>
/// Erro de negócio estruturado: código estável para clientes, mensagem em
/// português pronta para exibição e tipo que define o status HTTP.
/// </summary>
public sealed record Error(
    string Code,
    string Message,
    ErrorType Type,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static Error Validation(string code, string message) =>
        new(code, message, ErrorType.Validation);

    public static Error Validation(
        string code,
        string message,
        IReadOnlyDictionary<string, string[]> errors) =>
        new(code, message, ErrorType.Validation, errors);

    public static Error NotFound(string code, string message) =>
        new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) =>
        new(code, message, ErrorType.Conflict);

    public static Error Failure(string code, string message) =>
        new(code, message, ErrorType.Failure);
}
