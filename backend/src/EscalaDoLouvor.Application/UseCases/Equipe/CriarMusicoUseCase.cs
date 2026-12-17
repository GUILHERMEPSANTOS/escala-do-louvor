using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>Cadastro de músico/cantor (POST /api/musicos).</summary>
public sealed class CriarMusicoUseCase(
    IMusicoRepository musicos,
    IUnitOfWork unitOfWork,
    IValidator<MusicoRequestDto> validator)
{
    public async Task<Result<MusicoDto>> ExecuteAsync(
        MusicoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<MusicoDto>(validation.Error!);
        }

        var instruments = InputRules.ConverterInstrumentos(requisicao.Instrumentos);
        if (instruments.IsFailure)
        {
            return Result.Failure<MusicoDto>(instruments.Error!);
        }

        var created = Musico.Criar(InputRules.Aparado(requisicao.Name), instruments.Value);
        if (created.IsFailure)
        {
            return Result.Failure<MusicoDto>(created.Error!);
        }

        musicos.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(
            created.Value, new Dictionary<int, UsoMusico>()));
    }
}
