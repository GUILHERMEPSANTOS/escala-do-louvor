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
        SetResponseRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ConverterDataIso(requisicao.Date, "data");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<ResponseResultDto>(parsedDate.Error!);
        }

        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<ResponseResultDto>(validation.Error!);
        }

        var data = CalendarioEscala.SundayOfWeek(parsedDate.Value);
        var musico = await musicos.GetByIdAsync(
            requisicao.MusicoId!.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.MusicoNaoEncontrado());
        }

        if (!Instrumentos.TryParse(requisicao.Instrumento, out var instrumento))
        {
            return Result.Failure<ResponseResultDto>(AppErrors.InstrumentoInvalido());
        }

        if (requisicao.Status is not ("can" or "cannot"))
        {
            return Result.Failure<ResponseResultDto>(AppErrors.StatusRespostaInvalido());
        }

        var escala = await escalas.GetByDateAsync(data, cancellationToken);
        if (escala is null)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.EscalaNaoEncontrada());
        }

        if (escala.MusicoPara(instrumento) != musico.Id)
        {
            return Result.Failure<ResponseResultDto>(AppErrors.MusicoNaoEscalado(
                musico.Name, Instrumentos.ParaNome(instrumento)));
        }

        var resposta = new RespostaVoluntario(
            data,
            musico.Id,
            instrumento,
            requisicao.Status == "can" ? StatusResposta.Can : StatusResposta.Cannot);
        await respostas.ReplaceAsync(resposta, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        MusicianDto? sugestao = null;
        if (resposta.Status == StatusResposta.Cannot)
        {
            var todasEscalas = await escalas.GetAllReadOnlyAsync(cancellationToken);
            var contexto = EstadoMapper.ParaContextoAssistente(
                await hinos.GetAllReadOnlyAsync(cancellationToken),
                await musicos.GetAllReadOnlyAsync(cancellationToken),
                todasEscalas,
                await respostas.GetAllReadOnlyAsync(cancellationToken),
                DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
            var substitute = SugestorSubstituto.Suggest(contexto, data, instrumento);
            if (substitute is not null)
            {
                sugestao = EstadoMapper.ToDto(
                    substitute, UsoEscala.MusicianUsageFrom(todasEscalas));
            }
        }

        return Result.Success(new ResponseResultDto(EstadoMapper.ToDto(resposta), sugestao));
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
        ApplySubstituteRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ConverterDataIso(requisicao.Date, "data");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(parsedDate.Error!);
        }

        if (!Instrumentos.TryParse(requisicao.Instrumento, out var instrumento))
        {
            return Result.Failure<SundayPlanDto>(AppErrors.InstrumentoInvalido());
        }

        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(validation.Error!);
        }

        var data = CalendarioEscala.SundayOfWeek(parsedDate.Value);
        var escala = await escalas.GetByDateAsync(data, cancellationToken);
        if (escala is null)
        {
            return Result.Failure<SundayPlanDto>(AppErrors.EscalaNaoEncontrada());
        }

        var merged = escala.AlocacoesPorInstrumento()
            .ToDictionary(
                pair => Instrumentos.ParaNome(pair.Key),
                pair => (int?)pair.Value);
        merged[Instrumentos.ParaNome(instrumento)] = requisicao.MusicoId;

        var checkedAssignments = await assignmentValidator.ValidateAsync(
            merged, cancellationToken);
        if (checkedAssignments.IsFailure)
        {
            return Result.Failure<SundayPlanDto>(checkedAssignments.Error!);
        }

        escala.SubstituirAlocacoes(checkedAssignments.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(escala));
    }
}
