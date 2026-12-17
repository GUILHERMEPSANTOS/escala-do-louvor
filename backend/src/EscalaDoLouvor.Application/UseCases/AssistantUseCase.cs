using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Assistente (POST /api/assistant): problemas, explicação de um domingo,
/// perguntas em linguagem natural e resumo para WhatsApp. Todas as
/// respostas vêm das regras do domínio, sem serviço externo.
/// </summary>
public sealed class AssistantUseCase(
    IHymnRepository hymns,
    IMusicianRepository musicians,
    IPlanRepository plans,
    IVolunteerResponseRepository responses,
    IValidator<AssistantRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<AssistantProblemsDto>> ProblemsAsync(
        AssistantRequestDto request,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(request, cancellationToken);
        return context.IsFailure
            ? Result.Failure<AssistantProblemsDto>(context.Error!)
            : Result.Success(new AssistantProblemsDto(
                ProblemDetector.Detect(context.Value)
                    .Select(StateMapper.ToDto)
                    .ToList()));
    }

    public async Task<Result<AssistantExplainDto>> ExplainAsync(
        AssistantRequestDto request,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(request, cancellationToken);
        if (context.IsFailure)
        {
            return Result.Failure<AssistantExplainDto>(context.Error!);
        }

        var date = SundayFor(request);
        return date.IsFailure
            ? Result.Failure<AssistantExplainDto>(date.Error!)
            : Result.Success(new AssistantExplainDto(
                PlanExplainer.ExplainPlan(context.Value, date.Value)));
    }

    public async Task<Result<AssistantAskDto>> AskAsync(
        AssistantRequestDto request,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(request, cancellationToken);
        return context.IsFailure
            ? Result.Failure<AssistantAskDto>(context.Error!)
            : Result.Success(new AssistantAskDto(
                AssistantQuestions.Answer(context.Value, request.Question!)));
    }

    public async Task<Result<AssistantWhatsAppDto>> WhatsAppAsync(
        AssistantRequestDto request,
        CancellationToken cancellationToken)
    {
        var context = await BuildContextAsync(request, cancellationToken);
        if (context.IsFailure)
        {
            return Result.Failure<AssistantWhatsAppDto>(context.Error!);
        }

        var date = SundayFor(request);
        return date.IsFailure
            ? Result.Failure<AssistantWhatsAppDto>(date.Error!)
            : Result.Success(new AssistantWhatsAppDto(
                WhatsAppSummaryBuilder.Build(context.Value, date.Value)));
    }

    private async Task<Result<AssistantContext>> BuildContextAsync(
        AssistantRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<AssistantContext>(validation.Error!);
        }

        var context = StateMapper.ToAssistantContext(
            await hymns.GetAllReadOnlyAsync(cancellationToken),
            await musicians.GetAllReadOnlyAsync(cancellationToken),
            await plans.GetAllReadOnlyAsync(cancellationToken),
            await responses.GetAllReadOnlyAsync(cancellationToken),
            DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
        return Result.Success(context);
    }

    private static Result<DateOnly> SundayFor(AssistantRequestDto request)
    {
        var parsed = InputRules.ParseIsoDate(request.Date, "date");
        return parsed.IsFailure
            ? Result.Failure<DateOnly>(parsed.Error!)
            : Result.Success(ScheduleCalendar.SundayOfWeek(parsed.Value));
    }
}
