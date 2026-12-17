using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Gera escalas por trimestre, mês ou data específica (POST /api/generate).
/// Domingos confirmados do período são preservados; os contadores de
/// partida vêm do histórico fora do período, como no algoritmo original.
/// A troca dos rascunhos do período é transacional.
/// </summary>
public sealed class GerarEscalasUseCase(
    IHinoRepository hinos,
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IUnitOfWork unitOfWork,
    IValidator<GerarEscalasRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<GerarEscalasResponseDto>> ExecuteAsync(
        GerarEscalasRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<GerarEscalasResponseDto>(validation.Error!);
        }

        var domingos = DomingosPara(requisicao);
        if (domingos.IsFailure)
        {
            return Result.Failure<GerarEscalasResponseDto>(domingos.Error!);
        }

        if (domingos.Value.Count == 0)
        {
            return Result.Failure<GerarEscalasResponseDto>(AppErrors.SemDomingosNoPeriodo());
        }

        var todosHinos = await hinos.GetAllAsync(cancellationToken);
        var todosMusicos = await musicos.GetAllAsync(cancellationToken);
        var todasEscalas = await escalas.GetAllAsync(cancellationToken);
        var datasAlvo = domingos.Value.ToHashSet();

        var historico = todasEscalas.Where(escala => !datasAlvo.Contains(escala.Date)).ToList();
        var entrada = new EntradaGeracaoEscala(
            todosHinos,
            todosMusicos,
            todasEscalas,
            EstadoMapper.MapaIndisponibilidades(todosMusicos),
            UsoEscala.UsoHinosDe(historico),
            UsoEscala.UsoMusicosDe(historico));

        var generated = GeradorEscala.Gerar(
            entrada,
            domingos.Value,
            InputRules.Optional(requisicao.PalavraDoLider));
        if (generated.IsFailure)
        {
            return Result.Failure<GerarEscalasResponseDto>(generated.Error!);
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            foreach (var draft in todasEscalas.Where(
                escala => datasAlvo.Contains(escala.Date) && !escala.EstaConfirmada))
            {
                escalas.Remove(draft);
            }

            foreach (var escala in generated.Value.Where(escala => !escala.EstaConfirmada))
            {
                escalas.Add(escala);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return Result.Success(new GerarEscalasResponseDto(
            generated.Value.Select(EstadoMapper.ToDto).ToList()));
    }

    private Result<IReadOnlyList<DateOnly>> DomingosPara(GerarEscalasRequestDto requisicao)
    {
        if (requisicao.Modo == "quarter")
        {
            var data = InputRules.ConverterDataIso(requisicao.Date, "data");
            return data.IsFailure
                ? Result.Failure<IReadOnlyList<DateOnly>>(data.Error!)
                : Result.Success(CalendarioEscala.DomingosDoTrimestre(data.Value));
        }

        if (requisicao.Modo == "data")
        {
            var data = InputRules.ConverterDataIso(requisicao.Date, "data");
            return data.IsFailure
                ? Result.Failure<IReadOnlyList<DateOnly>>(data.Error!)
                : Result.Success<IReadOnlyList<DateOnly>>(
                    [CalendarioEscala.DomingoDaSemana(data.Value)]);
        }

        if (requisicao.Ano is null || requisicao.Mes is null
            || requisicao.Mes < 1 || requisicao.Mes > 12)
        {
            return Result.Failure<IReadOnlyList<DateOnly>>(AppErrors.ParametrosMesInvalidos());
        }

        var hoje = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        return Result.Success(CalendarioEscala.DomingosDoMes(
            requisicao.Ano.Value, requisicao.Mes.Value, hoje));
    }
}
