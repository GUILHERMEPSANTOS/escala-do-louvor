using EscalaDoLouvor.Api.Http;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace EscalaDoLouvor.Api.Controllers;

/// <summary>Exportação da escala em Excel (.xlsx).</summary>
[ApiController]
[Route("api/export")]
public sealed class ExportController(ExportExcelUseCase exportExcel) : ControllerBase
{
    private const string XlsxContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await exportExcel.ExecuteAsync(null, cancellationToken);
        return result.IsSuccess
            ? File(result.Value, XlsxContentType, ExportExcelUseCase.FileName)
            : ResultExtensions.Problem(result.Error!, HttpContext);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post(
        [FromBody] ExportRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await exportExcel.ExecuteAsync(request, cancellationToken);
        return result.IsSuccess
            ? File(result.Value, XlsxContentType, ExportExcelUseCase.FileName)
            : ResultExtensions.Problem(result.Error!, HttpContext);
    }
}
