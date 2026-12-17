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
public sealed class ExportarExcelUseCase(
    IHinoRepository hinos,
    IMusicoRepository musicos,
    IEscalaRepository escalas,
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

            foreach (var raw in InputRules.ItensAparados(request.Datas))
            {
                var parsed = InputRules.ConverterDataIso(raw, "dates");
                if (parsed.IsFailure)
                {
                    return Result.Failure<byte[]>(parsed.Error!);
                }

                dates.Add(parsed.Value);
            }
        }

        var allHymns = await hinos.GetAllReadOnlyAsync(cancellationToken);
        var allMusicians = await musicos.GetAllReadOnlyAsync(cancellationToken);
        var allPlans = await escalas.GetAllReadOnlyAsync(cancellationToken);

        var exportedPlans = (dates.Count == 0
                ? allPlans
                : allPlans.Where(plan => dates.Contains(plan.Date)).ToList())
            .OrderBy(plan => plan.Date)
            .ToList();

        var bytes = exporter.Export(
            LinhasExcel.Escala(exportedPlans, allHymns, allMusicians),
            LinhasExcel.Repertorio(allHymns, UsoEscala.HymnUsageFrom(allPlans)),
            LinhasExcel.Equipe(allMusicians, UsoEscala.MusicianUsageFrom(allPlans)));
        return Result.Success(bytes);
    }
}
