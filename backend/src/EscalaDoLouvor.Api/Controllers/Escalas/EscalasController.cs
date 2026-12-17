using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Ajuste manual de um domingo da escala.</summary>
[ApiController]
[Route("api/escalas")]
public sealed class EscalasController(AtualizarEscalaUseCase updatePlan) : ControllerBase
{
    [HttpPatch("{date}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Patch(
        string date,
        [FromBody] UpdatePlanRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await updatePlan.ExecuteAsync(date, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
