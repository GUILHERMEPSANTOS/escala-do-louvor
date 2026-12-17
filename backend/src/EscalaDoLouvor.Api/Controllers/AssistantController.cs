using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>
/// Assistente: { kind: "problems" } | { kind: "explain", date } |
/// { kind: "ask", question } | { kind: "whatsapp", date }.
/// </summary>
[ApiController]
[Route("api/assistant")]
public sealed class AssistantController(AssistantUseCase assistant) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] AssistantRequestDto request,
        CancellationToken cancellationToken)
    {
        return request.Kind switch
        {
            "problems" => (await assistant.ProblemsAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            "explain" => (await assistant.ExplainAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            "ask" => (await assistant.AskAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            "whatsapp" => (await assistant.WhatsAppAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            _ => ResultExtensions.Problem(AppErrors.InvalidAssistantKind(), HttpContext),
        };
    }
}
