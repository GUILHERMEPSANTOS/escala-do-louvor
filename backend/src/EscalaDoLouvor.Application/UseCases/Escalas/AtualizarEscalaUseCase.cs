using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Ajuste manual de um domingo (PATCH /api/escalas/{data}): hinos, equipe,
/// palavra do líder e status. A data é ajustada para o domingo da semana.
/// Todas as validações acontecem antes de aplicar qualquer mudança.
/// </summary>
public sealed class AtualizarEscalaUseCase(
    IHinoRepository hinos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<AtualizarEscalaRequestDto> validator,
    AlocacaoEscalaValidator assignmentValidator,
    TimeProvider timeProvider)
{
    public async Task<Result<EscalaDomingoDto>> ExecuteAsync(
        string data,
        AtualizarEscalaRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<EscalaDomingoDto>(validation.Error!);
        }

        var parsedDate = InputRules.ConverterDataIso(data, "data");
        if (parsedDate.IsFailure)
        {
            return Result.Failure<EscalaDomingoDto>(parsedDate.Error!);
        }

        var domingo = CalendarioEscala.DomingoDaSemana(parsedDate.Value);
        var escala = await escalas.GetByDateAsync(domingo, cancellationToken);
        if (escala is null)
        {
            return Result.Failure<EscalaDomingoDto>(AppErrors.EscalaNaoEncontrada());
        }

        IReadOnlyList<int>? hinosIds = null;
        if (requisicao.HinosIds is not null)
        {
            var checkedHymns = await ValidarHinosIdsAsync(requisicao.HinosIds, cancellationToken);
            if (checkedHymns.IsFailure)
            {
                return Result.Failure<EscalaDomingoDto>(checkedHymns.Error!);
            }

            hinosIds = checkedHymns.Value;
        }

        IReadOnlyDictionary<Instrumento, int>? alocacoes = null;
        if (requisicao.Alocacoes is not null)
        {
            var checkedAssignments = await assignmentValidator.ValidateAsync(
                requisicao.Alocacoes, cancellationToken);
            if (checkedAssignments.IsFailure)
            {
                return Result.Failure<EscalaDomingoDto>(checkedAssignments.Error!);
            }

            alocacoes = checkedAssignments.Value;
        }

        if (hinosIds is not null)
        {
            escala.SubstituirHinos(hinosIds);
        }

        if (alocacoes is not null)
        {
            escala.SubstituirAlocacoes(alocacoes);
        }

        if (requisicao.PalavraDoLider is not null)
        {
            escala.DefinirPalavraDoLider(requisicao.PalavraDoLider);
        }

        if (requisicao.Status == "confirmed")
        {
            escala.Confirmar(timeProvider.GetUtcNow());
        }
        else if (requisicao.Status == "draft")
        {
            escala.ReabrirRascunho();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(escala));
    }

    private async Task<Result<IReadOnlyList<int>>> ValidarHinosIdsAsync(
        IReadOnlyList<int> hinosIds,
        CancellationToken cancellationToken)
    {
        if (hinosIds.Count != 2)
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "escala.hymn_ids_count",
                "O campo \"hinosIds\" deve ter exatamente 2 hinos."));
        }

        if (hinosIds[0] == hinosIds[1])
        {
            return Result.Failure<IReadOnlyList<int>>(Error.Validation(
                "escala.hymns_distinct",
                "Escolha 2 hinos diferentes para o domingo."));
        }

        foreach (var id in hinosIds)
        {
            if (await hinos.GetByIdAsync(id, cancellationToken) is null)
            {
                return Result.Failure<IReadOnlyList<int>>(
                    AppErrors.HinoForaDoRepertorio(id));
            }
        }

        return Result.Success(hinosIds);
    }

}
