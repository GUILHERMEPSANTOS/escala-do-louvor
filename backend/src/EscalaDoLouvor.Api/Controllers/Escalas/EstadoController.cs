using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Estado completo do aplicativo.</summary>
[ApiController]
[Route("api/state")]
public sealed class EstadoController(ObterEstadoUseCase getState) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var resultado = await getState.ExecuteAsync(cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
