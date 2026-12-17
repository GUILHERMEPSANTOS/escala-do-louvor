using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Indisponibilidades da equipe.</summary>
[ApiController]
[Route("api/indisponiveis")]
public sealed class IndisponibilidadesController(DefinirIndisponibilidadeUseCase setUnavailable)
    : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Put(
        [FromBody] DefinirIndisponibilidadeRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await setUnavailable.ExecuteAsync(requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
