using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Equipe de músicos e cantores.</summary>
[ApiController]
[Route("api/musicians")]
public sealed class MusiciansController(
    CreateMusicianUseCase createMusician,
    UpdateMusicianUseCase updateMusician,
    DeleteMusicianUseCase deleteMusician) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] MusicianRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await createMusician.ExecuteAsync(request, cancellationToken);
        return result.ToActionResult(HttpContext, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Put(
        string id,
        [FromBody] MusicianRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await updateMusician.ExecuteAsync(id, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        string id,
        CancellationToken cancellationToken)
    {
        var result = await deleteMusician.ExecuteAsync(id, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
