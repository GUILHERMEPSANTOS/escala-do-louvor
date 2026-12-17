using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>Edição de hino (PUT /api/hinos/{id}).</summary>
public sealed class AtualizarHinoUseCase(
    IHinoRepository hinos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<HinoRequestDto> validator)
{
    public async Task<Result<HinoDto>> ExecuteAsync(
        string id,
        HinoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.HinoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<HinoDto>(parsedId.Error!);
        }

        var hino = await hinos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (hino is null)
        {
            return Result.Failure<HinoDto>(AppErrors.HinoNaoEncontrado());
        }

        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<HinoDto>(validation.Error!);
        }

        var updated = hino.Atualizar(
            InputRules.Aparado(requisicao.Titulo),
            InputRules.Optional(requisicao.TomMusical),
            InputRules.Optional(requisicao.TomReferencia),
            InputRules.Optional(requisicao.Letra),
            InputRules.ItensAparados(requisicao.PalavrasChave));
        if (updated.IsFailure)
        {
            return Result.Failure<HinoDto>(updated.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var uso = UsoEscala.UsoHinosDe(
            await escalas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(EstadoMapper.ToDto(hino, uso));
    }
}
