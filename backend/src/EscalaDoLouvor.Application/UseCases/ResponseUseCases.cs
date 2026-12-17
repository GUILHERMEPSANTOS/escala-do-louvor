using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Registra "Posso"/"Não posso" (POST /api/responses). Recusar não troca
/// ninguém: devolve o substituto sugerido para a pessoa confirmar.
/// </summary>
public sealed class SetResponseUseCase(
    IHymnRepository hymns,
    IMusicianRepository musicians,
    IPlanRepository plans,
    IVolunteerResponseRepository responses,
    IUnitOfWork unitOfWork,
    IValidator<SetResponseRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<ResponseResultDto>> ExecuteAsync(
        SetResponseRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ParseIsoDate(request.Date, "date");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<ResponseResultDto>(parsedDate.Error!);
        }

        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<ResponseResultDto>(validation.Error!);
        }

        var date = ScheduleCalendar.SundayOfWeek(parsedDate.Value);
        var musician = await musicians.GetByIdAsync(
            request.MusicianId!.Value, cancellationToken);
        if (musician is null)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.MusicianNotFound());
        }

        if (!Instruments.TryParse(request.Instrument, out var instrument))
        {
            return Result.Failure<ResponseResultDto>(AppErrors.InvalidInstrument());
        }

        if (request.Status is not ("can" or "cannot"))
        {
            return Result.Failure<ResponseResultDto>(AppErrors.InvalidResponseStatus());
        }

        var plan = await plans.GetByDateAsync(date, cancellationToken);
        if (plan is null)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.PlanNotFound());
        }

        if (plan.MusicianFor(instrument) != musician.Id)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.MusicianNotAssigned(
                musician.Name, Instruments.ToName(instrument)));
        }

        var response = new VolunteerResponse(
            date,
            musician.Id,
            instrument,
            request.Status == "can" ? ResponseStatus.Can : ResponseStatus.Cannot);
        await responses.ReplaceAsync(response, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        MusicianDto? suggestion = null;
        if (response.Status == ResponseStatus.Cannot)
        {
            var allPlans = await plans.GetAllReadOnlyAsync(cancellationToken);
            var context = StateMapper.ToAssistantContext(
                await hymns.GetAllReadOnlyAsync(cancellationToken),
                await musicians.GetAllReadOnlyAsync(cancellationToken),
                allPlans,
                await responses.GetAllReadOnlyAsync(cancellationToken),
                DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
            var substitute = SubstituteSuggester.Suggest(context, date, instrument);
            if (substitute is not null)
            {
                suggestion = StateMapper.ToDto(
                    substitute, ScheduleUsage.MusicianUsageFrom(allPlans));
            }
        }

        return Result.Success(new ResponseResultDto(StateMapper.ToDto(response), suggestion));
    }
}

/// <summary>
/// Aplica a troca de substituto (POST /api/substitute), reaplicando a
/// validação completa das atribuições do domingo.
/// </summary>
public sealed class ApplySubstituteUseCase(
    IPlanRepository plans,
    IUnitOfWork unitOfWork,
    IValidator<ApplySubstituteRequestDto> validator,
    PlanAssignmentValidator assignmentValidator)
{
    public async Task<Result<SundayPlanDto>> ExecuteAsync(
        ApplySubstituteRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ParseIsoDate(request.Date, "date");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(parsedDate.Error!);
        }

        if (!Instruments.TryParse(request.Instrument, out var instrument))
        {
            return Result.Failure<SundayPlanDto>(AppErrors.InvalidInstrument());
        }

        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(validation.Error!);
        }

        var date = ScheduleCalendar.SundayOfWeek(parsedDate.Value);
        var plan = await plans.GetByDateAsync(date, cancellationToken);
        if (plan is null)
        {
            return Result.Failure<SundayPlanDto>(AppErrors.PlanNotFound());
        }

        var merged = plan.AssignmentsByInstrument()
            .ToDictionary(
                pair => Instruments.ToName(pair.Key),
                pair => (int?)pair.Value);
        merged[Instruments.ToName(instrument)] = request.MusicianId;

        var checkedAssignments = await assignmentValidator.ValidateAsync(
            merged, cancellationToken);
        if (checkedAssignments.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(checkedAssignments.Error!);
        }

        plan.ReplaceAssignments(checkedAssignments.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(StateMapper.ToDto(plan));
    }
}
