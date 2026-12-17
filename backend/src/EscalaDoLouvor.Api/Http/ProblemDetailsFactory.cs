using EscalaDoLouvor.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Http;

/// <summary>
/// Única estratégia de tradução de erros para HTTP: todo
/// <see cref="Error"/> vira ProblemDetails (RFC 7807) com o status do
/// seu tipo, a mensagem em português em <c>detail</c> e as extensões
/// <c>code</c> e <c>message</c> que a interface lê. Falhas de validação
/// com vários campos incluem também o dicionário <c>errors</c>.
/// </summary>
public static class ProblemDetailsFactory
{
    public static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError,
    };

    public static ProblemDetails FromError(Error error, HttpContext httpContext)
    {
        var status = StatusCodeFor(error.Type);
        var problema = new ProblemDetails
        {
            Type = $"https://httpstatuses.com/{status}",
            Title = TitleFor(error.Type),
            Status = status,
            Detail = error.Message,
            Instance = httpContext.Request.Path,
        };
        problema.Extensions["code"] = error.Code;
        problema.Extensions["message"] = error.Message;
        if (error.Errors is { Count: > 0 })
        {
            problema.Extensions["errors"] = error.Errors;
        }

        return problema;
    }

    public static ProblemDetails InternalError(HttpContext httpContext) =>
        FromError(
            Error.Failure("internal.error", "Erro interno. Tente novamente."),
            httpContext);

    public static ProblemDetails InvalidBody(HttpContext httpContext) =>
        FromError(
            Error.Validation(
                "validation.invalid_body",
                "O corpo da requisição deve ser JSON válido."),
            httpContext);

    private static string TitleFor(ErrorType type) => type switch
    {
        ErrorType.Validation => "Requisição inválida",
        ErrorType.NotFound => "Não encontrado",
        ErrorType.Conflict => "Conflito",
        ErrorType.Unauthorized => "Não autorizado",
        ErrorType.Forbidden => "Acesso negado",
        _ => "Erro interno",
    };
}

/// <summary>Converte o Result Pattern em respostas HTTP.</summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this Result<T> result,
        HttpContext httpContext,
        int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
        {
            return new ObjectResult(result.Value) { StatusCode = successStatusCode };
        }

        return Problema(result.Error!, httpContext);
    }

    public static IActionResult Problema(Error error, HttpContext httpContext)
    {
        var problema = ProblemDetailsFactory.FromError(error, httpContext);
        return new ObjectResult(problema)
        {
            StatusCode = problema.Status,
            ContentTypes = { "application/problem+json" },
        };
    }
}
