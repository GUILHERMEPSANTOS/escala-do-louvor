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
        ExportRequestDto? requisicao,
        CancellationToken cancellationToken)
    {
        var datas = new List<DateOnly>();
        if (requisicao is not null)
        {
            var validation = (await validator.ValidateAsync(requisicao, cancellationToken))
                .ToResult();
            if (validation.IsFailure)
            {
                return Result.Failure<byte[]>(validation.Error!);
            }

            foreach (var bruto in InputRules.ItensAparados(requisicao.Datas))
            {
                var parsed = InputRules.ConverterDataIso(bruto, "datas");
                if (parsed.IsFailure)
                {
                    return Result.Failure<byte[]>(parsed.Error!);
                }

                datas.Add(parsed.Value);
            }
        }

        var todosHinos = await hinos.GetAllReadOnlyAsync(cancellationToken);
        var todosMusicos = await musicos.GetAllReadOnlyAsync(cancellationToken);
        var todasEscalas = await escalas.GetAllReadOnlyAsync(cancellationToken);

        var exportedPlans = (datas.Count == 0
                ? todasEscalas
                : todasEscalas.Where(escala => datas.Contains(escala.Date)).ToList())
            .OrderBy(escala => escala.Date)
            .ToList();

        var bytes = exporter.Export(
            LinhasExcel.Escala(exportedPlans, todosHinos, todosMusicos),
            LinhasExcel.Repertorio(todosHinos, UsoEscala.HymnUsageFrom(todasEscalas)),
            LinhasExcel.Equipe(todosMusicos, UsoEscala.MusicianUsageFrom(todasEscalas)));
        return Result.Success(bytes);
    }
}
