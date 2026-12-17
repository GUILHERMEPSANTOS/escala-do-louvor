using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>
/// Remoção de músico/cantor (DELETE /api/musicos/{id}). As atribuições
/// e indisponibilidades saem junto (cascata no banco), como na API
/// original; as respostas já registradas são mantidas.
/// </summary>
public sealed class RemoverMusicoUseCase(
    IMusicoRepository musicos,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<OkDto>> ExecuteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.MusicoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<OkDto>(parsedId.Error!);
        }

        var musico = await musicos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<OkDto>(AppErrors.MusicoNaoEncontrado());
        }

        musicos.Remove(musico);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new OkDto(true));
    }
}
