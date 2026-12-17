using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Troca de substituto em uma função de um domingo.</summary>
[ApiController]
[Route("api/substitute")]
public sealed class SubstituicaoController(AplicarSubstitutoUseCase applySubstitute)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Post(
        [FromBody] AplicarSubstitutoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await applySubstitute.ExecuteAsync(requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
