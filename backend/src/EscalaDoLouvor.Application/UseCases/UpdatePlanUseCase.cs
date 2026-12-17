using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Ajuste manual de um domingo (PATCH /api/plans/{date}): hinos, equipe,
/// palavra do líder e status. A data é ajustada para o domingo da semana.
/// Todas as validações acontecem antes de aplicar qualquer mudança.
/// </summary>
public sealed class UpdatePlanUseCase(
    IHymnRepository hymns,
    IPlanRepository plans,
    IUnitOfWork unitOfWork,
    IValidator<UpdatePlanRequestDto> validator,
    PlanAssignmentValidator assignmentValidator,
    TimeProvider timeProvider)
{
    public async Task<Result<SundayPlanDto>> ExecuteAsync(
        string date,
        UpdatePlanRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(validation.Error!);
        }

        var parsedDate = InputRules.ParseIsoDate(date, "date");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(parsedDate.Error!);
        }

        var sunday = ScheduleCalendar.SundayOfWeek(parsedDate.Value);
        var plan = await plans.GetByDateAsync(sunday, cancellationToken);
        if (plan is null)
        {
            return Result.Failure<SundayPlanDto>(AppErrors.PlanNotFound());
        }

        IReadOnlyList<int>? hymnIds = null;
        if (request.HymnIds is not null)
        {
            var checkedHymns = await ValidateHymnIdsAsync(request.HymnIds, cancellationToken);
            if (checkedHymns.IsFailure)
            {
                return Result.Failure<SundayPlanDto>(checkedHymns.Error!);
            }

            hymnIds = checkedHymns.Value;
        }

        IReadOnlyDictionary<Instrument, int>? assignments = null;
        if (request.Assignments is not null)
        {
            var checkedAssignments = await assignmentValidator.ValidateAsync(
                request.Assignments, cancellationToken);
            if (checkedAssignments.IsFailure)
            {
                return Result.Failure<SundayPlanDto>(checkedAssignments.Error!);
            }

            assignments = checkedAssignments.Value;
        }

        if (hymnIds is not null)
        {
            plan.ReplaceHymns(hymnIds);
        }

        if (assignments is not null)
        {
            plan.ReplaceAssignments(assignments);
        }

        if (request.LeaderWords is not null)
        {
            plan.SetLeaderWords(request.LeaderWords);
        }

        if (request.Status == "confirmed")
        {
            plan.Confirm(timeProvider.GetUtcNow());
        }
        else if (request.Status == "draft")
        {
            plan.ReopenDraft();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(StateMapper.ToDto(plan));
    }

    private async Task<Result<IReadOnlyList<int>>> ValidateHymnIdsAsync(
        IReadOnlyList<int> hymnIds,
        CancellationToken cancellationToken)
    {
        if (hymnIds.Count != 2)
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "plan.hymn_ids_count",
                "O campo \"hymnIds\" deve ter exatamente 2 hinos."));
        }

        if (hymnIds[0] == hymnIds[1])
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "plan.hymns_distinct",
                "Escolha 2 hinos diferentes para o domingo."));
        }

        foreach (var id in hymnIds)
        {
            if (await hymns.GetByIdAsync(id, cancellationToken) is null)
            {
                return Result.Failure<IReadOnlyList<int>>(
                    AppErrors.HymnNotInRepertoire(id));
            }
        }

        return Result.Success(hymnIds);
    }

}
