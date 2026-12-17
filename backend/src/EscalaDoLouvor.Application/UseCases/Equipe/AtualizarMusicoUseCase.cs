using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>Edição de músico/cantor (PUT /api/musicos/{id}).</summary>
public sealed class AtualizarMusicoUseCase(
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<MusicoRequestDto> validator)
{
    public async Task<Result<MusicoDto>> ExecuteAsync(
        string id,
        MusicoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.MusicoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<MusicoDto>(parsedId.Error!);
        }

        var musico = await musicos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<MusicoDto>(AppErrors.MusicoNaoEncontrado());
        }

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

        var updated = musico.Atualizar(InputRules.Aparado(requisicao.Name), instruments.Value);
        if (updated.IsFailure)
        {
            return Result.Failure<MusicoDto>(updated.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var uso = UsoEscala.UsoMusicosDe(
            await escalas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(EstadoMapper.ToDto(musico, uso));
    }
}
