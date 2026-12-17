using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>
/// Assistente: { tipo: "problemas" } | { tipo: "explain", data } |
/// { tipo: "ask", pergunta } | { tipo: "whatsapp", data }.
/// </summary>
[ApiController]
[Route("api/assistant")]
public sealed class AssistenteController(AssistenteUseCase assistant) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] AssistenteRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        return requisicao.Kind switch
        {
            "problemas" => (await assistant.ProblemasAsync(requisicao, cancellationToken))
                .ToActionResult(HttpContext),
            "explain" => (await assistant.ExplicarAsync(requisicao, cancellationToken))
                .ToActionResult(HttpContext),
            "ask" => (await assistant.PerguntarAsync(requisicao, cancellationToken))
                .ToActionResult(HttpContext),
            "whatsapp" => (await assistant.WhatsAppAsync(requisicao, cancellationToken))
                .ToActionResult(HttpContext),
            _ => ResultExtensions.Problema(AppErrors.TipoAssistenteInvalido(), HttpContext),
        };
    }
}
