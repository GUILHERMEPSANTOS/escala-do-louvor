using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>Cadastro de hino (POST /api/hymns).</summary>
public sealed class CreateHymnUseCase(
    IHymnRepository hymns,
    IUnitOfWork unitOfWork,
    IValidator<HymnRequestDto> validator)
{
    public async Task<Result<HymnDto>> ExecuteAsync(
        HymnRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<HymnDto>(validation.Error!);
        }

        var created = Hymn.Create(
            InputRules.Trimmed(request.Title),
            InputRules.Optional(request.MusicalKey),
            InputRules.Optional(request.ReferenceKey),
            InputRules.Optional(request.Lyrics),
            InputRules.TrimmedItems(request.Keywords));
        if (created.IsFailure)
        {
            return Result.Failure<HymnDto>(created.Error!);
        }

        hymns.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(StateMapper.ToDto(
            created.Value, new Dictionary<int, HymnUsage>()));
    }
}

/// <summary>Edição de hino (PUT /api/hymns/{id}).</summary>
public sealed class UpdateHymnUseCase(
    IHymnRepository hymns,
    IPlanRepository plans,
    IUnitOfWork unitOfWork,
    IValidator<HymnRequestDto> validator)
{
    public async Task<Result<HymnDto>> ExecuteAsync(
        string id,
        HymnRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ParseId(id, AppErrors.InvalidHymnId());
        if (parsedId.IsFailure)
        {
            return Result.Failure<HymnDto>(parsedId.Error!);
        }

        var hymn = await hymns.GetByIdAsync(parsedId.Value, cancellationToken);
        if (hymn is null)
        {
            return Result.Failure<HymnDto>(AppErrors.HymnNotFound());
        }

        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<HymnDto>(validation.Error!);
        }

        var updated = hymn.Update(
            InputRules.Trimmed(request.Title),
            InputRules.Optional(request.MusicalKey),
            InputRules.Optional(request.ReferenceKey),
            InputRules.Optional(request.Lyrics),
            InputRules.TrimmedItems(request.Keywords));
        if (updated.IsFailure)
        {
            return Result.Failure<HymnDto>(updated.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var usage = ScheduleUsage.HymnUsageFrom(
            await plans.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(StateMapper.ToDto(hymn, usage));
    }
}

/// <summary>
/// Remoção de hino (DELETE /api/hymns/{id}). Bloqueia quando o repertório
/// ficaria abaixo de 2 hinos ou quando o hino já está em alguma escala.
/// </summary>
public sealed class DeleteHymnUseCase(
    IHymnRepository hymns,
    IPlanRepository plans,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<OkDto>> ExecuteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ParseId(id, AppErrors.InvalidHymnId());
        if (parsedId.IsFailure)
        {
            return Result.Failure<OkDto>(parsedId.Error!);
        }

        var hymn = await hymns.GetByIdAsync(parsedId.Value, cancellationToken);
        if (hymn is null)
        {
            return Result.Failure<OkDto>(AppErrors.HymnNotFound());
        }

        if (await hymns.CountAsync(cancellationToken) <= 2)
        {
            return Result.Failure<OkDto>(AppErrors.HymnMinRepertoire());
        }

        if (await plans.AnyPlanUsesHymnAsync(parsedId.Value, cancellationToken))
        {
            return Result.Failure<OkDto>(AppErrors.HymnInUse());
        }

        hymns.Remove(hymn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new OkDto(true));
    }
}
