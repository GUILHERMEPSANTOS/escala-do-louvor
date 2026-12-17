using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;
/// <summary>
/// Aplica a troca de substituto (POST /api/substitute), reaplicando a
/// validação completa das atribuições do domingo.
/// </summary>
public sealed class AplicarSubstitutoUseCase(
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<AplicarSubstitutoRequestDto> validator,
    AlocacaoEscalaValidator assignmentValidator)
{
    public async Task<Result<EscalaDomingoDto>> ExecuteAsync(
        AplicarSubstitutoRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedDate = InputRules.ConverterDataIso(requisicao.Date, "data");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<EscalaDomingoDto>(parsedDate.Error!);
        }

        if (!Instrumentos.TryParse(requisicao.Instrumento, out var instrumento))
        {
            return Result.Failure<EscalaDomingoDto>(AppErrors.InstrumentoInvalido());
        }

        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<EscalaDomingoDto>(validation.Error!);
        }

        var data = CalendarioEscala.DomingoDaSemana(parsedDate.Value);
        var escala = await escalas.GetByDateAsync(data, cancellationToken);
        if (escala is null)
        {
            return Result.Failure<EscalaDomingoDto>(AppErrors.EscalaNaoEncontrada());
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
            return Result.Failure<EscalaDomingoDto>(checkedAssignments.Error!);
        }

        escala.SubstituirAlocacoes(checkedAssignments.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(escala));
    }
}
