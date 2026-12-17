using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Validation;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;
using FluentValidation;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Exportação em Excel (GET/POST /api/export): abas Escala, Repertório e
/// Equipe. Sem datas, exporta todas as escalas; os contadores das abas
/// Repertório/Equipe são sempre globais.
/// </summary>
public sealed class ExportExcelUseCase(
    IHymnRepository hymns,
    IMusicianRepository musicians,
    IPlanRepository plans,
    IExcelExporter exporter,
    IValidator<ExportRequestDto> validator)
{
    public const string FileName = "escala-hinos-de-domingo.xlsx";

    public async Task<Result<byte[]>> ExecuteAsync(
        ExportRequestDto? request,
        CancellationToken cancellationToken)
    {
        var dates = new List<DateOnly>();
        if (request is not null)
        {
            var validation = (await validator.ValidateAsync(request, cancellationToken))
                .ToResult();
            if (validation.IsFailure)
            {
                return Result.Failure<byte[]>(validation.Error!);
            }

            foreach (var raw in InputRules.TrimmedItems(request.Dates))
            {
                var parsed = InputRules.ParseIsoDate(raw, "dates");
                if (parsed.IsFailure)
                {
                    return Result.Failure<byte[]>(parsed.Error!);
                }

                dates.Add(parsed.Value);
            }
        }

        var allHymns = await hymns.GetAllReadOnlyAsync(cancellationToken);
        var allMusicians = await musicians.GetAllReadOnlyAsync(cancellationToken);
        var allPlans = await plans.GetAllReadOnlyAsync(cancellationToken);

        var exportedPlans = (dates.Count == 0
                ? allPlans
                : allPlans.Where(plan => dates.Contains(plan.Date)).ToList())
            .OrderBy(plan => plan.Date)
            .ToList();

        var bytes = exporter.Export(
            ExcelRows.Escala(exportedPlans, allHymns, allMusicians),
            ExcelRows.Repertorio(allHymns, ScheduleUsage.HymnUsageFrom(allPlans)),
            ExcelRows.Equipe(allMusicians, ScheduleUsage.MusicianUsageFrom(allPlans)));
        return Result.Success(bytes);
    }
}
