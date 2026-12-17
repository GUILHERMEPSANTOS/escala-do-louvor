using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Registra "Posso"/"Não posso" (POST /api/respostas). Recusar não troca
/// ninguém: devolve o substituto sugerido para a pessoa confirmar.
/// </summary>
public sealed class RegistrarRespostaUseCase(
    IHinoRepository hinos,
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IRespostaVoluntarioRepository respostas,
    IUnitOfWork unitOfWork,
    IValidator<SetResponseRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<ResponseResultDto>> ExecuteAsync(
        SetResponseRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ConverterDataIso(request.Date, "date");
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

        var date = CalendarioEscala.SundayOfWeek(parsedDate.Value);
        var musico = await musicos.GetByIdAsync(
            request.MusicoId!.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.MusicoNaoEncontrado());
        }

        if (!Instrumentos.TryParse(request.Instrumento, out var instrumento))
        {
            return Result.Failure<ResponseResultDto>(AppErrors.InstrumentoInvalido());
        }

        if (request.Status is not ("can" or "cannot"))
        {
            return Result.Failure<ResponseResultDto>(AppErrors.StatusRespostaInvalido());
        }

        var plan = await escalas.GetByDateAsync(date, cancellationToken);
        if (plan is null)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.EscalaNaoEncontrada());
        }

        if (plan.MusicoPara(instrumento) != musico.Id)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.MusicoNaoEscalado(
                musico.Name, Instrumentos.ParaNome(instrumento)));
        }

        var response = new RespostaVoluntario(
            date,
            musico.Id,
            instrumento,
            request.Status == "can" ? StatusResposta.Can : StatusResposta.Cannot);
        await respostas.ReplaceAsync(response, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        MusicianDto? sugestao = null;
        if (response.Status == StatusResposta.Cannot)
        {
            var allPlans = await escalas.GetAllReadOnlyAsync(cancellationToken);
            var contexto = EstadoMapper.ParaContextoAssistente(
                await hinos.GetAllReadOnlyAsync(cancellationToken),
                await musicos.GetAllReadOnlyAsync(cancellationToken),
                allPlans,
                await respostas.GetAllReadOnlyAsync(cancellationToken),
                DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
            var substitute = SugestorSubstituto.Suggest(contexto, date, instrumento);
            if (substitute is not null)
            {
                sugestao = EstadoMapper.ToDto(
                    substitute, UsoEscala.MusicianUsageFrom(allPlans));
            }
        }

        return Result.Success(new ResponseResultDto(EstadoMapper.ToDto(response), sugestao));
    }
}

/// <summary>
/// Aplica a troca de substituto (POST /api/substitute), reaplicando a
/// validação completa das atribuições do domingo.
/// </summary>
public sealed class AplicarSubstitutoUseCase(
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<ApplySubstituteRequestDto> validator,
    AlocacaoEscalaValidator assignmentValidator)
{
    public async Task<Result<SundayPlanDto>> ExecuteAsync(
        ApplySubstituteRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ConverterDataIso(request.Date, "date");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(parsedDate.Error!);
        }

        if (!Instrumentos.TryParse(request.Instrumento, out var instrumento))
        {
            return Result.Failure<SundayPlanDto>(AppErrors.InstrumentoInvalido());
        }

        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(validation.Error!);
        }

        var date = CalendarioEscala.SundayOfWeek(parsedDate.Value);
        var plan = await escalas.GetByDateAsync(date, cancellationToken);
        if (plan is null)
        {
            return Result.Failure<SundayPlanDto>(AppErrors.EscalaNaoEncontrada());
        }

        var merged = plan.AlocacoesPorInstrumento()
            .ToDictionary(
                pair => Instrumentos.ParaNome(pair.Key),
                pair => (int?)pair.Value);
        merged[Instrumentos.ParaNome(instrumento)] = request.MusicoId;

        var checkedAssignments = await assignmentValidator.ValidateAsync(
            merged, cancellationToken);
        if (checkedAssignments.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(checkedAssignments.Error!);
        }

        plan.SubstituirAlocacoes(checkedAssignments.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(plan));
    }
}
