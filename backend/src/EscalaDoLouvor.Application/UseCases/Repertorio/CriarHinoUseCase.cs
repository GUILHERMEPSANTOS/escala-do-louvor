using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>Cadastro de hino (POST /api/hinos).</summary>
public sealed class CriarHinoUseCase(
    IHinoRepository hinos,
    IUnitOfWork unitOfWork,
    IValidator<HinoRequestDto> validator)
{
    public async Task<Result<HinoDto>> ExecuteAsync(
        HinoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<HinoDto>(validation.Error!);
        }

        var created = Hino.Criar(
            InputRules.Aparado(requisicao.Titulo),
            InputRules.Optional(requisicao.TomMusical),
            InputRules.Optional(requisicao.TomReferencia),
            InputRules.Optional(requisicao.Letra),
            InputRules.ItensAparados(requisicao.PalavrasChave));
        if (created.IsFailure)
        {
            return Result.Failure<HinoDto>(created.Error!);
        }

        hinos.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(
            created.Value, new Dictionary<int, UsoHino>()));
    }
}
