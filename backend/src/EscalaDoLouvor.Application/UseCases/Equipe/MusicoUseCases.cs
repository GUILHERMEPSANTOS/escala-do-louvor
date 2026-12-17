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
    IValidator<MusicianRequestDto> validator)
{
    public async Task<Result<MusicianDto>> ExecuteAsync(
        MusicianRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<MusicianDto>(validation.Error!);
        }

        var instruments = InputRules.ConverterInstrumentos(request.Instrumentos);
        if (instruments.IsFailure)
        {
            return Result.Failure<MusicianDto>(instruments.Error!);
        }

        var created = Musico.Create(InputRules.Aparado(request.Name), instruments.Value);
        if (created.IsFailure)
        {
            return Result.Failure<MusicianDto>(created.Error!);
        }

        musicos.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(EstadoMapper.ToDto(
            created.Value, new Dictionary<int, UsoMusico>()));
    }
}

/// <summary>Edição de músico/cantor (PUT /api/musicos/{id}).</summary>
public sealed class AtualizarMusicoUseCase(
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<MusicianRequestDto> validator)
{
    public async Task<Result<MusicianDto>> ExecuteAsync(
        string id,
        MusicianRequestDto request,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.MusicoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<MusicianDto>(parsedId.Error!);
        }

        var musico = await musicos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<MusicianDto>(AppErrors.MusicoNaoEncontrado());
        }

        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<MusicianDto>(validation.Error!);
        }

        var instruments = InputRules.ConverterInstrumentos(request.Instrumentos);
        if (instruments.IsFailure)
        {
            return Result.Failure<MusicianDto>(instruments.Error!);
        }

        var updated = musico.Update(InputRules.Aparado(request.Name), instruments.Value);
        if (updated.IsFailure)
        {
            return Result.Failure<MusicianDto>(updated.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var uso = UsoEscala.MusicianUsageFrom(
            await escalas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(EstadoMapper.ToDto(musico, uso));
    }
}

/// <summary>
/// Remoção de músico/cantor (DELETE /api/musicos/{id}). As atribuições
/// e indisponibilidades saem junto (cascata no banco), como na API
/// original; as respostas já registradas são mantidas.
/// </summary>
public sealed class RemoverMusicoUseCase(
    IMusicoRepository musicos,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<OkDto>> ExecuteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        var parsedId = InputRules.ConverterId(id, AppErrors.MusicoIdInvalido());
        if (parsedId.IsFailure)
        {
            return Result.Failure<OkDto>(parsedId.Error!);
        }

        var musico = await musicos.GetByIdAsync(parsedId.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<OkDto>(AppErrors.MusicoNaoEncontrado());
        }

        musicos.Remove(musico);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(new OkDto(true));
    }
}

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
    IValidator<SetUnavailableRequestDto> validator)
{
    public async Task<Result<AppStateDto>> ExecuteAsync(
        SetUnavailableRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<AppStateDto>(validation.Error!);
        }

        var musico = await musicos.GetByIdAsync(
            request.MusicoId!.Value, cancellationToken);
        if (musico is null)
        {
            return Result.Failure<AppStateDto>(AppErrors.MusicoNaoEncontrado());
        }

        var dates = new List<DateOnly>();
        foreach (var raw in InputRules.ItensAparados(request.Datas))
        {
            var parsed = InputRules.ConverterDataIso(raw, "dates");
            if (parsed.IsFailure)
            {
                return Result.Failure<AppStateDto>(parsed.Error!);
            }

            dates.Add(parsed.Value);
        }

        musico.DefinirDatasIndisponiveis(dates);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var state = EstadoMapper.ParaEstadoApp(
            await hinos.GetAllReadOnlyAsync(cancellationToken),
            await musicos.GetAllReadOnlyAsync(cancellationToken),
            await escalas.GetAllReadOnlyAsync(cancellationToken),
            await respostas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(state);
    }
}
