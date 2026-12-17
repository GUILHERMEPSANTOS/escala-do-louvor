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
public sealed class AssistenteUseCase(
    IHinoRepository hinos,
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IRespostaVoluntarioRepository respostas,
    IValidator<AssistantRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<AssistantProblemsDto>> ProblemasAsync(
        AssistantRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        return contexto.IsFailure
            ? Result.Failure<AssistantProblemsDto>(contexto.Error!)
            : Result.Success(new AssistantProblemsDto(
                DetectorProblemas.Detect(contexto.Value)
                    .Select(EstadoMapper.ToDto)
                    .ToList()));
    }

    public async Task<Result<AssistantExplainDto>> ExplicarAsync(
        AssistantRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        if (contexto.IsFailure)
        {
            return Result.Failure<AssistantExplainDto>(contexto.Error!);
        }

        var data = DomingoPara(requisicao);
        return data.IsFailure
            ? Result.Failure<AssistantExplainDto>(data.Error!)
            : Result.Success(new AssistantExplainDto(
                ExplicadorEscala.ExplicarEscala(contexto.Value, data.Value)));
    }

    public async Task<Result<AssistantAskDto>> PerguntarAsync(
        AssistantRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        return contexto.IsFailure
            ? Result.Failure<AssistantAskDto>(contexto.Error!)
            : Result.Success(new AssistantAskDto(
                PerguntasAssistente.Resposta(contexto.Value, requisicao.Pergunta!)));
    }

    public async Task<Result<AssistantWhatsAppDto>> WhatsAppAsync(
        AssistantRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        if (contexto.IsFailure)
        {
            return Result.Failure<AssistantWhatsAppDto>(contexto.Error!);
        }

        var data = DomingoPara(requisicao);
        return data.IsFailure
            ? Result.Failure<AssistantWhatsAppDto>(data.Error!)
            : Result.Success(new AssistantWhatsAppDto(
                ConstrutorResumoWhatsApp.Build(contexto.Value, data.Value)));
    }

    private async Task<Result<ContextoAssistente>> MontarContextoAsync(
        AssistantRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<ContextoAssistente>(validation.Error!);
        }

        var contexto = EstadoMapper.ParaContextoAssistente(
            await hinos.GetAllReadOnlyAsync(cancellationToken),
            await musicos.GetAllReadOnlyAsync(cancellationToken),
            await escalas.GetAllReadOnlyAsync(cancellationToken),
            await respostas.GetAllReadOnlyAsync(cancellationToken),
            DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
        return Result.Success(contexto);
    }

    private static Result<DateOnly> DomingoPara(AssistantRequestDto requisicao)
    {
        var parsed = InputRules.ConverterDataIso(requisicao.Date, "data");
        return parsed.IsFailure
            ? Result.Failure<DateOnly>(parsed.Error!)
            : Result.Success(CalendarioEscala.SundayOfWeek(parsed.Value));
    }
}
