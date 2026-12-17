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
    IValidator<HymnRequestDto> validator)
{
    public async Task<Result<HymnDto>> ExecuteAsync(
        HymnRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<HymnDto>(validation.Error!);
        }

        var created = Hino.Create(
            InputRules.Aparado(requisicao.Titulo),
            InputRules.Optional(requisicao.TomMusical),
            InputRules.Optional(requisicao.TomReferencia),
            InputRules.Optional(requisicao.Letra),
            InputRules.ItensAparados(requisicao.PalavrasChave));
        if (created.IsFailure)
        {
            return Result.Failure<HymnDto>(created.Error!);
        }

        hinos.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(
            created.Value, new Dictionary<int, UsoHino>()));
    }
}

/// <summary>Edição de hino (PUT /api/hinos/{id}).</summary>
public sealed class AtualizarHinoUseCase(
    IHinoRepository hinos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<HymnRequestDto> validator)
{
    public async Task<Result<HymnDto>> ExecuteAsync(
        string id,
        HymnRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.HinoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<HymnDto>(parsedId.Error!);
        }

        var hino = await hinos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (hino is null)
        {
            return Result.Failure<HymnDto>(AppErrors.HinoNaoEncontrado());
        }

        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<HymnDto>(validation.Error!);
        }

        var updated = hino.Update(
            InputRules.Aparado(requisicao.Titulo),
            InputRules.Optional(requisicao.TomMusical),
            InputRules.Optional(requisicao.TomReferencia),
            InputRules.Optional(requisicao.Letra),
            InputRules.ItensAparados(requisicao.PalavrasChave));
        if (updated.IsFailure)
        {
            return Result.Failure<HymnDto>(updated.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var uso = UsoEscala.HymnUsageFrom(
            await escalas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(EstadoMapper.ToDto(hino, uso));
    }
}

/// <summary>
/// Remoção de hino (DELETE /api/hinos/{id}). Bloqueia quando o repertório
/// ficaria abaixo de 2 hinos ou quando o hino já está em alguma escala.
/// </summary>
public sealed class RemoverHinoUseCase(
    IHinoRepository hinos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<OkDto>> ExecuteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.HinoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<OkDto>(parsedId.Error!);
        }

        var hino = await hinos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (hino is null)
        {
            return Result.Failure<OkDto>(AppErrors.HinoNaoEncontrado());
        }

        if (await hinos.CountAsync(cancellationToken) <= 2)
        {
            return Result.Failure<OkDto>(AppErrors.RepertorioMinimoHinos());
        }

        if (await escalas.AnyPlanUsesHymnAsync(parsedId.Value, cancellationToken))
        {
            return Result.Failure<OkDto>(AppErrors.HinoEmUso());
        }

        hinos.Remove(hino);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new OkDto(true));
    }
}
