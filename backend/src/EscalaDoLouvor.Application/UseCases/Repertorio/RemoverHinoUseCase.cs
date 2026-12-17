using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>
/// Remoção de hino (DELETE /api/hinos/{id}). Bloqueia quando o repertório
/// ficaria abaixo de 2 hinos ou quando o hino já está em alguma escala.
/// </summary>
public sealed class RemoverHinoUseCase(
    IHinoRepository hinos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<OkDto>> ExecuteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.HinoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<OkDto>(parsedId.Error!);
        }

        var hino = await hinos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (hino is null)
        {
            return Result.Failure<OkDto>(AppErrors.HinoNaoEncontrado());
        }

        if (await hinos.CountAsync(cancellationToken) <= 2)
        {
            return Result.Failure<OkDto>(AppErrors.RepertorioMinimoHinos());
        }

        if (await escalas.AnyPlanUsesHymnAsync(parsedId.Value, cancellationToken))
        {
            return Result.Failure<OkDto>(AppErrors.HinoEmUso());
        }

        hinos.Remove(hino);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new OkDto(true));
    }
}
