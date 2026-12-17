using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Geração de escalas por trimestre, mês ou data específica.</summary>
[ApiController]
[Route("api/generate")]
public sealed class GeracaoController(GerarEscalasUseCase generatePlans) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] GerarEscalasRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await generatePlans.ExecuteAsync(requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
