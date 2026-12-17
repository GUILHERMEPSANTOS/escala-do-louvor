using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>Cadastro de músico/cantor (POST /api/musicians).</summary>
public sealed class CreateMusicianUseCase(
    IMusicianRepository musicians,
    IUnitOfWork unitOfWork,
    IValidator<MusicianRequestDto> validator)
{
    public async Task<Result<MusicianDto>> ExecuteAsync(
        MusicianRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<MusicianDto>(validation.Error!);
        }

        var instruments = InputRules.ParseInstruments(request.Instruments);
        if (instruments.IsFailure)
        {
            return Result.Failure<MusicianDto>(instruments.Error!);
        }

        var created = Musician.Create(InputRules.Trimmed(request.Name), instruments.Value);
        if (created.IsFailure)
        {
            return Result.Failure<MusicianDto>(created.Error!);
        }

        musicians.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(StateMapper.ToDto(
            created.Value, new Dictionary<int, MusicianUsage>()));
    }
}

/// <summary>Edição de músico/cantor (PUT /api/musicians/{id}).</summary>
public sealed class UpdateMusicianUseCase(
    IMusicianRepository musicians,
    IPlanRepository plans,
    IUnitOfWork unitOfWork,
    IValidator<MusicianRequestDto> validator)
{
    public async Task<Result<MusicianDto>> ExecuteAsync(
        string id,
        MusicianRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ParseId(id, AppErrors.InvalidMusicianId());
        if (parsedId.IsFailure)
        {
            return Result.Failure<MusicianDto>(parsedId.Error!);
        }

        var musician = await musicians.GetByIdAsync(parsedId.Value, cancellationToken);
        if (musician is null)
        {
            return Result.Failure<MusicianDto>(AppErrors.MusicianNotFound());
        }

        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<MusicianDto>(validation.Error!);
        }

        var instruments = InputRules.ParseInstruments(request.Instruments);
        if (instruments.IsFailure)
        {
            return Result.Failure<MusicianDto>(instruments.Error!);
        }

        var updated = musician.Update(InputRules.Trimmed(request.Name), instruments.Value);
        if (updated.IsFailure)
        {
            return Result.Failure<MusicianDto>(updated.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var usage = ScheduleUsage.MusicianUsageFrom(
            await plans.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(StateMapper.ToDto(musician, usage));
    }
}

/// <summary>
/// Remoção de músico/cantor (DELETE /api/musicians/{id}). As atribuições
/// e indisponibilidades saem junto (cascata no banco), como na API
/// original; as respostas já registradas são mantidas.
/// </summary>
public sealed class DeleteMusicianUseCase(
    IMusicianRepository musicians,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<OkDto>> ExecuteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ParseId(id, AppErrors.InvalidMusicianId());
        if (parsedId.IsFailure)
        {
            return Result.Failure<OkDto>(parsedId.Error!);
        }

        var musician = await musicians.GetByIdAsync(parsedId.Value, cancellationToken);
        if (musician is null)
        {
            return Result.Failure<OkDto>(AppErrors.MusicianNotFound());
        }

        musicians.Remove(musician);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new OkDto(true));
    }
}

/// <summary>
/// Define as datas indisponíveis de uma pessoa (PUT /api/unavailable) e
/// devolve o estado completo atualizado.
/// </summary>
public sealed class SetUnavailableUseCase(
    IHymnRepository hymns,
    IMusicianRepository musicians,
    IPlanRepository plans,
    IVolunteerResponseRepository responses,
    IUnitOfWork unitOfWork,
    IValidator<SetUnavailableRequestDto> validator)
{
    public async Task<Result<AppStateDto>> ExecuteAsync(
        SetUnavailableRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<AppStateDto>(validation.Error!);
        }

        var musician = await musicians.GetByIdAsync(
            request.MusicianId!.Value, cancellationToken);
        if (musician is null)
        {
            return Result.Failure<AppStateDto>(AppErrors.MusicianNotFound());
        }

        var dates = new List<DateOnly>();
        foreach (var raw in InputRules.TrimmedItems(request.Dates))
        {
            var parsed = InputRules.ParseIsoDate(raw, "dates");
            if (parsed.IsFailure)
            {
                return Result.Failure<AppStateDto>(parsed.Error!);
            }

            dates.Add(parsed.Value);
        }

        musician.SetUnavailableDates(dates);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var state = StateMapper.ToAppState(
            await hymns.GetAllReadOnlyAsync(cancellationToken),
            await musicians.GetAllReadOnlyAsync(cancellationToken),
            await plans.GetAllReadOnlyAsync(cancellationToken),
            await responses.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(state);
    }
}
