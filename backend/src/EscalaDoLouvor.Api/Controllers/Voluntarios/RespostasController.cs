using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Respostas "Posso"/"Não posso" dos voluntários.</summary>
[ApiController]
[Route("api/respostas")]
public sealed class RespostasController(RegistrarRespostaUseCase setResponse) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Post(
        [FromBody] RegistrarRespostaRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await setResponse.ExecuteAsync(requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
