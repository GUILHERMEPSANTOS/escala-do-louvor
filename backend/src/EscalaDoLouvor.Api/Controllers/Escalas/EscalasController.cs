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
    [HttpPatch("{data}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Patch(
        string data,
        [FromBody] AtualizarEscalaRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await updatePlan.ExecuteAsync(data, requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
