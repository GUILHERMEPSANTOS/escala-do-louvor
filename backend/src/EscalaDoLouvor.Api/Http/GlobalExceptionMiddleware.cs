using System.Text.Json;

namespace EscalaDoLouvor.Api.Http;

/// <summary>
/// Última linha de defesa: qualquer exceção não tratada vira um
/// ProblemDetails 500 genérico, sem stack trace nem dados sensíveis na
/// resposta. O detalhe completo fica só no log do servidor.
/// </summary>
public sealed class GlobalExceptionMiddleware(
    RequestDelegate proximo,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await proximo(httpContext);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Erro interno ao processar {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);

            if (httpContext.Response.HasStarted)
            {
                throw;
            }

            var problema = ProblemDetailsFactory.InternalError(httpContext);
            httpContext.Response.StatusCode = problema.Status!.Value;
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsync(
                JsonSerializer.Serialize(problema, JsonOptions()),
                httpContext.RequestAborted);
        }
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };
}
