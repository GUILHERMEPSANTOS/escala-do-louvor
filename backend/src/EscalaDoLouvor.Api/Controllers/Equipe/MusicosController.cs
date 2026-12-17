using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Equipe de músicos e cantores.</summary>
[ApiController]
[Route("api/musicos")]
public sealed class MusicosController(
    CriarMusicoUseCase createMusician,
    AtualizarMusicoUseCase updateMusician,
    RemoverMusicoUseCase deleteMusician) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] MusicianRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await createMusician.ExecuteAsync(requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Put(
        string id,
        [FromBody] MusicianRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await updateMusician.ExecuteAsync(id, requisicao, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        string id,
        CancellationToken cancellationToken)
    {
        var resultado = await deleteMusician.ExecuteAsync(id, cancellationToken);
        return resultado.ToActionResult(HttpContext);
    }
}
