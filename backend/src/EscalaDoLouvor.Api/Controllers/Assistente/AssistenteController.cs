using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>
/// Assistente: { kind: "problemas" } | { kind: "explain", date } |
/// { kind: "ask", pergunta } | { kind: "whatsapp", date }.
/// </summary>
[ApiController]
[Route("api/assistant")]
public sealed class AssistenteController(AssistenteUseCase assistant) : ControllerBase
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
            "problemas" => (await assistant.ProblemasAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            "explain" => (await assistant.ExplicarAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            "ask" => (await assistant.PerguntarAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            "whatsapp" => (await assistant.WhatsAppAsync(request, cancellationToken))
                .ToActionResult(HttpContext),
            _ => ResultExtensions.Problema(AppErrors.TipoAssistenteInvalido(), HttpContext),
        };
    }
}
