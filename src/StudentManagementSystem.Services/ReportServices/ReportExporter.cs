using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace StudentManagementSystem.Services.ReportServices;

public sealed class ReportExporter : IReportExporter
{
    static ReportExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] ToPdf(ReportTable table)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Segoe UI"));

                page.Header().Column(column =>
                {
                    column.Item().Text(table.Title).FontSize(16).Bold().FontColor(Colors.Blue.Darken2);
                    column.Item().PaddingBottom(8).Text(table.Subtitle).FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Content().Table(t =>
                {
                    t.ColumnsDefinition(columns =>
                    {
                        for (var i = 0; i < table.Columns.Count; i++)
                            columns.RelativeColumn();
                    });

                    t.Header(header =>
                    {
                        foreach (var name in table.Columns)
                        {
                            header.Cell()
                                .Background(Colors.Blue.Darken2)
                                .Padding(4)
                                .Text(name).Bold().FontColor(Colors.White);
                        }
                    });

                    foreach (var row in table.Rows)
                    {
                        for (var i = 0; i < table.Columns.Count; i++)
                        {
                            var value = i < row.Length ? row[i] : string.Empty;
                            t.Cell()
                                .BorderBottom(0.5f)
                                .BorderColor(Colors.Grey.Lighten2)
                                .Padding(4)
                                .Text(value ?? string.Empty);
                        }
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    public byte[] ToExcel(ReportTable table)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Report");
        var columnCount = Math.Max(1, table.Columns.Count);

        sheet.Cell(1, 1).Value = table.Title;
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 16;
        sheet.Cell(2, 1).Value = table.Subtitle;
        sheet.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;

        const int headerRow = 4;
        var widths = new int[columnCount];

        for (var c = 0; c < table.Columns.Count; c++)
        {
            sheet.Cell(headerRow, c + 1).Value = table.Columns[c];
            widths[c] = table.Columns[c].Length;
        }

        var headerRange = sheet.Range(headerRow, 1, headerRow, columnCount);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#2563EB");

        var rowIndex = headerRow + 1;
        foreach (var row in table.Rows)
        {
            for (var c = 0; c < table.Columns.Count; c++)
            {
                var value = c < row.Length ? row[c] ?? string.Empty : string.Empty;
                sheet.Cell(rowIndex, c + 1).Value = value;
                if (value.Length > widths[c])
                    widths[c] = value.Length;
            }
            rowIndex++;
        }

        for (var c = 0; c < columnCount; c++)
            sheet.Column(c + 1).Width = Math.Min(60, widths[c] + 3);

        if (table.Rows.Count > 0)
        {
            var body = sheet.Range(headerRow, 1, rowIndex - 1, columnCount);
            body.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            body.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            body.Style.Border.InsideBorderColor = XLColor.LightGray;
            body.Style.Border.OutsideBorderColor = XLColor.LightGray;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
