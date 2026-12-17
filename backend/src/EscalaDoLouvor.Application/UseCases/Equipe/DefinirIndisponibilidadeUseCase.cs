using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>
/// Define as datas indisponíveis de uma pessoa (PUT /api/indisponiveis) e
/// devolve o estado completo atualizado.
/// </summary>
public sealed class DefinirIndisponibilidadeUseCase(
    IHinoRepository hinos,
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IRespostaVoluntarioRepository respostas,
    IUnitOfWork unitOfWork,
    IValidator<DefinirIndisponibilidadeRequestDto> validator)
{
    public async Task<Result<EstadoAppDto>> ExecuteAsync(
        DefinirIndisponibilidadeRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<EstadoAppDto>(validation.Error!);
        }

        var musico = await musicos.GetByIdAsync(
            requisicao.MusicoId!.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<EstadoAppDto>(AppErrors.MusicoNaoEncontrado());
        }

        var datas = new List<DateOnly>();
        foreach (var bruto in InputRules.ItensAparados(requisicao.Datas))
        {
            var parsed = InputRules.ConverterDataIso(bruto, "datas");
            if (parsed.IsFailure)
            {
                return Result.Failure<EstadoAppDto>(parsed.Error!);
            }

            datas.Add(parsed.Value);
        }

        musico.DefinirDatasIndisponiveis(datas);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var state = EstadoMapper.ParaEstadoApp(
            await hinos.GetAllReadOnlyAsync(cancellationToken),
            await musicos.GetAllReadOnlyAsync(cancellationToken),
            await escalas.GetAllReadOnlyAsync(cancellationToken),
            await respostas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(state);
    }
}
