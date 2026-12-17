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
    IValidator<GenerateRequestDto> validator,
    TimeProvider timeProvider)
{
    public async Task<Result<GenerateResponseDto>> ExecuteAsync(
        GenerateRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = (await validator.ValidateAsync(request, cancellationToken))
            .ToResult();
        if (validation.IsFailure)
        {
            return Result.Failure<GenerateResponseDto>(validation.Error!);
        }

        var sundays = DomingosPara(request);
        if (sundays.IsFailure)
        {
            return Result.Failure<GenerateResponseDto>(sundays.Error!);
        }

        if (sundays.Value.Count == 0)
        {
            return Result.Failure<GenerateResponseDto>(AppErrors.SemDomingosNoPeriodo());
        }

        var allHymns = await hinos.GetAllAsync(cancellationToken);
        var allMusicians = await musicos.GetAllAsync(cancellationToken);
        var allPlans = await escalas.GetAllAsync(cancellationToken);
        var targetDates = sundays.Value.ToHashSet();

        var history = allPlans.Where(plan => !targetDates.Contains(plan.Date)).ToList();
        var input = new EntradaGeracaoEscala(
            allHymns,
            allMusicians,
            allPlans,
            EstadoMapper.MapaIndisponibilidades(allMusicians),
            UsoEscala.HymnUsageFrom(history),
            UsoEscala.MusicianUsageFrom(history));

        var generated = GeradorEscala.Generate(
            input,
            sundays.Value,
            InputRules.Optional(request.PalavraDoLider));
        if (generated.IsFailure)
        {
            return Result.Failure<GenerateResponseDto>(generated.Error!);
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            foreach (var draft in allPlans.Where(
                plan => targetDates.Contains(plan.Date) && !plan.EstaConfirmada))
            {
                escalas.Remove(draft);
            }

            foreach (var plan in generated.Value.Where(plan => !plan.EstaConfirmada))
            {
                escalas.Add(plan);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return Result.Success(new GenerateResponseDto(
            generated.Value.Select(EstadoMapper.ToDto).ToList()));
    }

    private Result<IReadOnlyList<DateOnly>> DomingosPara(GenerateRequestDto request)
    {
        if (request.Modo == "quarter")
        {
            var date = InputRules.ConverterDataIso(request.Date, "date");
            return date.IsFailure
                ? Result.Failure<IReadOnlyList<DateOnly>>(date.Error!)
                : Result.Success(CalendarioEscala.SundaysOfQuarter(date.Value));
        }

        if (request.Modo == "date")
        {
            var date = InputRules.ConverterDataIso(request.Date, "date");
            return date.IsFailure
                ? Result.Failure<IReadOnlyList<DateOnly>>(date.Error!)
                : Result.Success<IReadOnlyList<DateOnly>>(
                    [CalendarioEscala.SundayOfWeek(date.Value)]);
        }

        if (request.Ano is null || request.Mes is null
            || request.Mes < 1 || request.Mes > 12)
        {
            return Result.Failure<IReadOnlyList<DateOnly>>(AppErrors.ParametrosMesInvalidos());
        }

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        return Result.Success(CalendarioEscala.SundaysOfMonth(
            request.Ano.Value, request.Mes.Value, today));
    }
}
