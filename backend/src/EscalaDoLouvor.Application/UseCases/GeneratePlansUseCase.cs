using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Gera escalas por trimestre, mês ou data específica (POST /api/generate).
/// Domingos confirmados do período são preservados; os contadores de
/// partida vêm do histórico fora do período, como no algoritmo original.
/// A troca dos rascunhos do período é transacional.
/// </summary>
public sealed class GeneratePlansUseCase(
    IHymnRepository hymns,
    IMusicianRepository musicians,
    IPlanRepository plans,
    IUnitOfWork unitOfWork,
    IValidator<GenerateRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<GenerateResponseDto>> ExecuteAsync(
        GenerateRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<GenerateResponseDto>(validation.Error!);
        }

        var sundays = SundaysFor(request);
        if (sundays.IsFailure)
        {
            return Result.Failure<GenerateResponseDto>(sundays.Error!);
        }

        if (sundays.Value.Count == 0)
        {
            return Result.Failure<GenerateResponseDto>(AppErrors.NoSundays());
        }

        var allHymns = await hymns.GetAllAsync(cancellationToken);
        var allMusicians = await musicians.GetAllAsync(cancellationToken);
        var allPlans = await plans.GetAllAsync(cancellationToken);
        var targetDates = sundays.Value.ToHashSet();

        var history = allPlans.Where(plan => !targetDates.Contains(plan.Date)).ToList();
        var input = new ScheduleGenerationInput(
            allHymns,
            allMusicians,
            allPlans,
            StateMapper.UnavailableMap(allMusicians),
            ScheduleUsage.HymnUsageFrom(history),
            ScheduleUsage.MusicianUsageFrom(history));

        var generated = ScheduleGenerator.Generate(
            input,
            sundays.Value,
            InputRules.Optional(request.LeaderWords));
        if (generated.IsFailure)
        {
            return Result.Failure<GenerateResponseDto>(generated.Error!);
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            foreach (var draft in allPlans.Where(
                plan => targetDates.Contains(plan.Date) && !plan.IsConfirmed))
            {
                plans.Remove(draft);
            }

            foreach (var plan in generated.Value.Where(plan => !plan.IsConfirmed))
            {
                plans.Add(plan);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return Result.Success(new GenerateResponseDto(
            generated.Value.Select(StateMapper.ToDto).ToList()));
    }

    private Result<IReadOnlyList<DateOnly>> SundaysFor(GenerateRequestDto request)
    {
        if (request.Mode == "quarter")
        {
            var date = InputRules.ParseIsoDate(request.Date, "date");
            return date.IsFailure
                ? Result.Failure<IReadOnlyList<DateOnly>>(date.Error!)
                : Result.Success(ScheduleCalendar.SundaysOfQuarter(date.Value));
        }

        if (request.Mode == "date")
        {
            var date = InputRules.ParseIsoDate(request.Date, "date");
            return date.IsFailure
                ? Result.Failure<IReadOnlyList<DateOnly>>(date.Error!)
                : Result.Success<IReadOnlyList<DateOnly>>(
                    [ScheduleCalendar.SundayOfWeek(date.Value)]);
        }

        if (request.Year is null || request.Month is null
            || request.Month < 1 || request.Month > 12)
        {
            return Result.Failure<IReadOnlyList<DateOnly>>(AppErrors.InvalidMonthParams());
        }

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        return Result.Success(ScheduleCalendar.SundaysOfMonth(
            request.Year.Value, request.Month.Value, today));
    }
}
