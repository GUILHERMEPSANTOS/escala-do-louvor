using ClosedXML.Excel;
using EscalaDoLouvor.Application.Abstractions;

namespace EscalaDoLouvor.Infrastructure.Excel;

/// <summary>
/// Escreve o .xlsx com ClosedXML a partir das linhas montadas pelo
/// domínio (abas Escala, Repertório e Equipe, com cabeçalho em negrito e
/// largura de colunas ajustada ao conteúdo).
/// </summary>
public sealed class ClosedXmlExcelExporter : IExcelExporter
{
    public byte[] Export(
        IReadOnlyList<IReadOnlyList<string>> escalaRows,
        IReadOnlyList<IReadOnlyList<string>> repertorioRows,
        IReadOnlyList<IReadOnlyList<string>> equipeRows)
    {
        using var workbook = new XLWorkbook();
        AddSheet(workbook, "Escala", escalaRows);
        AddSheet(workbook, "Repertório", repertorioRows);
        AddSheet(workbook, "Equipe", equipeRows);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void AddSheet(
        XLWorkbook workbook,
        string name,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var sheet = workbook.Worksheets.Add(name);
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
            {
                sheet.Cell(rowIndex + 1, columnIndex + 1).Value = row[columnIndex];
            }
        }

        if (rows.Count > 0)
        {
            sheet.Row(1).Style.Font.Bold = true;
            sheet.Columns().AdjustToContents();
        }
    }
}
