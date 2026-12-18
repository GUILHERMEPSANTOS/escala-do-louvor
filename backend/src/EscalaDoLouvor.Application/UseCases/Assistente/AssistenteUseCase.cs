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
    IValidator<AssistenteRequestDto> validator,
    TimeProvider timeProvider,
    IAssistenteLlmService? llm = null)
{
    public async Task<Result<ProblemasAssistenteDto>> ProblemasAsync(
        AssistenteRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);

        return contexto.IsFailure
            ? Result.Failure<ProblemasAssistenteDto>(contexto.Error!)
            : Result.Success(new ProblemasAssistenteDto(
                DetectorProblemas.Detectar(contexto.Value)
                    .Select(EstadoMapper.ToDto)
                    .ToList()));
    }

    public async Task<Result<ExplicacaoAssistenteDto>> ExplicarAsync(
        AssistenteRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        if (contexto.IsFailure)
        {
            return Result.Failure<ExplicacaoAssistenteDto>(contexto.Error!);
        }

        var data = DomingoPara(requisicao);
        return data.IsFailure
            ? Result.Failure<ExplicacaoAssistenteDto>(data.Error!)
            : Result.Success(new ExplicacaoAssistenteDto(
                ExplicadorEscala.ExplicarEscala(contexto.Value, data.Value)));
    }

    public async Task<Result<RespostaAssistenteDto>> PerguntarAsync(
        AssistenteRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        if (contexto.IsFailure)
        {
            return Result.Failure<RespostaAssistenteDto>(contexto.Error!);
        }

        if (llm is not null)
        {
            var respostaLlm = await llm.ResponderAsync(
                requisicao.Pergunta!,
                contexto.Value,
                cancellationToken);
            if (respostaLlm.IsSuccess && !string.IsNullOrWhiteSpace(respostaLlm.Value))
            {
                return Result.Success(new RespostaAssistenteDto(respostaLlm.Value));
            }
        }

        return Result.Success(new RespostaAssistenteDto(
            PerguntasAssistente.Resposta(contexto.Value, requisicao.Pergunta!)));
    }

    public async Task<Result<WhatsAppAssistenteDto>> WhatsAppAsync(
        AssistenteRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var contexto = await MontarContextoAsync(requisicao, cancellationToken);
        if (contexto.IsFailure)
        {
            return Result.Failure<WhatsAppAssistenteDto>(contexto.Error!);
        }

        var data = DomingoPara(requisicao);
        return data.IsFailure
            ? Result.Failure<WhatsAppAssistenteDto>(data.Error!)
            : Result.Success(new WhatsAppAssistenteDto(
                ConstrutorResumoWhatsApp.Construir(contexto.Value, data.Value)));
    }

    private async Task<Result<ContextoAssistente>> MontarContextoAsync(
        AssistenteRequestDto requisicao,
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

    private static Result<DateOnly> DomingoPara(AssistenteRequestDto requisicao)
    {
        var parsed = InputRules.ConverterDataIso(requisicao.Date, "data");
        return parsed.IsFailure
            ? Result.Failure<DateOnly>(parsed.Error!)
            : Result.Success(CalendarioEscala.DomingoDaSemana(parsed.Value));
    }
}
