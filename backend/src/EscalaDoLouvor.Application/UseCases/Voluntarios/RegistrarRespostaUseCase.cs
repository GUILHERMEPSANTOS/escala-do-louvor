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
    IValidator<RegistrarRespostaRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<ResultadoRespostaDto>> ExecuteAsync(
        RegistrarRespostaRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ConverterDataIso(requisicao.Date, "data");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<ResultadoRespostaDto>(parsedDate.Error!);
        }

        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<ResultadoRespostaDto>(validation.Error!);
        }

        var data = CalendarioEscala.DomingoDaSemana(parsedDate.Value);
        var musico = await musicos.GetByIdAsync(
            requisicao.MusicoId!.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<ResultadoRespostaDto>(AppErrors.MusicoNaoEncontrado());
        }

        if (!Instrumentos.TryParse(requisicao.Instrumento, out var instrumento))
        {
            return Result.Failure<ResultadoRespostaDto>(AppErrors.InstrumentoInvalido());
        }

        if (requisicao.Status is not ("can" or "cannot"))
        {
            return Result.Failure<ResultadoRespostaDto>(AppErrors.StatusRespostaInvalido());
        }

        var escala = await escalas.GetByDateAsync(data, cancellationToken);
        if (escala is null)
        {
            return Result.Failure<ResultadoRespostaDto>(AppErrors.EscalaNaoEncontrada());
        }

        if (escala.MusicoPara(instrumento) != musico.Id)
        {
            return Result.Failure<ResultadoRespostaDto>(AppErrors.MusicoNaoEscalado(
                musico.Name, Instrumentos.ParaNome(instrumento)));
        }

        var resposta = new RespostaVoluntario(
            data,
            musico.Id,
            instrumento,
            requisicao.Status == "can" ? StatusResposta.Can : StatusResposta.Cannot);
        await respostas.ReplaceAsync(resposta, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        MusicoDto? sugestao = null;
        if (resposta.Status == StatusResposta.Cannot)
        {
            var todasEscalas = await escalas.GetAllReadOnlyAsync(cancellationToken);
            var contexto = EstadoMapper.ParaContextoAssistente(
                await hinos.GetAllReadOnlyAsync(cancellationToken),
                await musicos.GetAllReadOnlyAsync(cancellationToken),
                todasEscalas,
                await respostas.GetAllReadOnlyAsync(cancellationToken),
                DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
            var substitute = SugestorSubstituto.Sugerir(contexto, data, instrumento);
            if (substitute is not null)
            {
                sugestao = EstadoMapper.ToDto(
                    substitute, UsoEscala.UsoMusicosDe(todasEscalas));
            }
        }

        return Result.Success(new ResultadoRespostaDto(EstadoMapper.ToDto(resposta), sugestao));
    }
}
