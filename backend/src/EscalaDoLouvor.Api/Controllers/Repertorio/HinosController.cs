using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Repertório de hinos.</summary>
[ApiController]
[Route("api/hinos")]
public sealed class HinosController(
    CriarHinoUseCase createHymn,
    AtualizarHinoUseCase updateHymn,
    RemoverHinoUseCase deleteHymn) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] HinoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await createHymn.ExecuteAsync(requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Put(
        string id,
        [FromBody] HinoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await updateHymn.ExecuteAsync(id, requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        string id,
        CancellationToken cancellationToken)
    {
        var resultado = await deleteHymn.ExecuteAsync(id, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
