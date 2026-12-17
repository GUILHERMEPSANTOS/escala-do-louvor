using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Ajuste manual de um domingo (PATCH /api/escalas/{date}): hinos, equipe,
/// palavra do líder e status. A data é ajustada para o domingo da semana.
/// Todas as validações acontecem antes de aplicar qualquer mudança.
/// </summary>
public sealed class AtualizarEscalaUseCase(
    IHinoRepository hinos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<UpdatePlanRequestDto> validator,
    AlocacaoEscalaValidator assignmentValidator,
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

        var parsedDate = InputRules.ConverterDataIso(date, "date");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(parsedDate.Error!);
        }

        var sunday = CalendarioEscala.SundayOfWeek(parsedDate.Value);
        var plan = await escalas.GetByDateAsync(sunday, cancellationToken);
        if (plan is null)
        {
            return Result.Failure<SundayPlanDto>(AppErrors.EscalaNaoEncontrada());
        }

        IReadOnlyList<int>? hinosIds = null;
        if (request.HinosIds is not null)
        {
            var checkedHymns = await ValidarHinosIdsAsync(request.HinosIds, cancellationToken);
            if (checkedHymns.IsFailure)
            {
                return Result.Failure<SundayPlanDto>(checkedHymns.Error!);
            }

            hinosIds = checkedHymns.Value;
        }

        IReadOnlyDictionary<Instrumento, int>? alocacoes = null;
        if (request.Alocacoes is not null)
        {
            var checkedAssignments = await assignmentValidator.ValidateAsync(
                request.Alocacoes, cancellationToken);
            if (checkedAssignments.IsFailure)
            {
                return Result.Failure<SundayPlanDto>(checkedAssignments.Error!);
            }

            alocacoes = checkedAssignments.Value;
        }

        if (hinosIds is not null)
        {
            plan.SubstituirHinos(hinosIds);
        }

        if (alocacoes is not null)
        {
            plan.SubstituirAlocacoes(alocacoes);
        }

        if (request.PalavraDoLider is not null)
        {
            plan.DefinirPalavraDoLider(request.PalavraDoLider);
        }

        if (request.Status == "confirmed")
        {
            plan.Confirmar(timeProvider.GetUtcNow());
        }
        else if (request.Status == "draft")
        {
            plan.ReabrirRascunho();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(plan));
    }

    private async Task<Result<IReadOnlyList<int>>> ValidarHinosIdsAsync(
        IReadOnlyList<int> hinosIds,
        CancellationToken cancellationToken)
    {
        if (hinosIds.Count != 2)
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "plan.hymn_ids_count",
                "O campo \"hinosIds\" deve ter exatamente 2 hinos."));
        }

        if (hinosIds[0] == hinosIds[1])
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "plan.hymns_distinct",
                "Escolha 2 hinos diferentes para o domingo."));
        }

        foreach (var id in hinosIds)
        {
            if (await hinos.GetByIdAsync(id, cancellationToken) is null)
            {
                return Result.Failure<IReadOnlyList<int>>(
                    AppErrors.HinoForaDoRepertorio(id));
            }
        }

        return Result.Success(hinosIds);
    }

}
