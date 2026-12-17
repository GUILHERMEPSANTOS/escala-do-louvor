using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Exportação da escala em Excel (.xlsx).</summary>
[ApiController]
[Route("api/export")]
public sealed class ExportacaoController(ExportarExcelUseCase exportExcel) : ControllerBase
{
    private const string XlsxContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var resultado = await exportExcel.ExecuteAsync(null, cancellationToken);
        return resultado.IsSuccess
            ? File(resultado.Value, XlsxContentType, ExportarExcelUseCase.FileName)
            : ResultExtensions.Problema(resultado.Error!, HttpContext);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] ExportarRequestDto requisicao,
        CancellationToken cancellationToken)
    {
        var resultado = await exportExcel.ExecuteAsync(requisicao, cancellationToken);
        return resultado.IsSuccess
            ? File(resultado.Value, XlsxContentType, ExportarExcelUseCase.FileName)
            : ResultExtensions.Problema(resultado.Error!, HttpContext);
    }
}
