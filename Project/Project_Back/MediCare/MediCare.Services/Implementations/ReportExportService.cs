using System.Globalization;
using ClosedXML.Excel;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services.Implementations
{
    /// <summary>Exports a ReportTable to PDF (QuestPDF) and Excel (ClosedXML).</summary>
    public class ReportExportService : IReportExportService
    {
        static ReportExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        /// <inheritdoc />
        public byte[] ExportToPdf(ReportTable table)
        {
            Validate(table);
            bool landscape = table.Columns.Count > 5;

            return Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(style => style.FontSize(10));

                    page.Header().Column(column =>
                    {
                        column.Item().Text(table.Title).Bold().FontSize(18);

                        if (!string.IsNullOrWhiteSpace(table.Subtitle))
                            column.Item().Text(table.Subtitle).FontColor(Colors.Grey.Darken1);

                        column.Item().Text($"Generated: {DateTime.Now:dd/MM/yyyy HH:mm}")
                            .FontSize(8).FontColor(Colors.Grey.Medium);

                        column.Item().PaddingTop(6).LineHorizontal(1);
                    });

                    page.Content().PaddingVertical(10).Element(container =>
                    {
                        if (table.Rows.Count == 0)
                        {
                            container.Text("No data for this report.");
                            return;
                        }
                        ComposeTable(container, table);
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("MediCare - Page ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf();
        }

        /// <inheritdoc />
        public byte[] ExportToExcel(ReportTable table)
        {
            Validate(table);

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(SafeSheetName(table.Title));

            int row = 1;
            sheet.Cell(row, 1).Value = table.Title;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Font.FontSize = 14;
            row++;

            if (!string.IsNullOrWhiteSpace(table.Subtitle))
            {
                sheet.Cell(row, 1).Value = table.Subtitle;
                row++;
            }

            row++;
            int headerRow = row;

            for (int c = 0; c < table.Columns.Count; c++)
            {
                var cell = sheet.Cell(headerRow, c + 1);
                cell.Value = table.Columns[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            int lastRow = headerRow;

            foreach (var dataRow in table.Rows)
            {
                lastRow++;
                for (int c = 0; c < table.Columns.Count; c++)
                {
                    object? value = c < dataRow.Length ? dataRow[c] : null;
                    var cell = sheet.Cell(lastRow, c + 1);
                    cell.Value = ToCellValue(value);
                    ApplyNumberFormat(cell, value);
                }
            }

            var range = sheet.Range(headerRow, 1, lastRow, table.Columns.Count);
            range.SetAutoFilter();
            for (int c = 1; c <= table.Columns.Count; c++)
            {
                sheet.Column(c).AdjustToContents(headerRow, lastRow);
            }
            sheet.SheetView.FreezeRows(headerRow);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void ComposeTable(IContainer container, ReportTable table)
        {
            container.Table(pdfTable =>
            {
                pdfTable.ColumnsDefinition(columns =>
                {
                    foreach (var _ in table.Columns) columns.RelativeColumn();
                });

                pdfTable.Header(header =>
                {
                    foreach (var name in table.Columns)
                        header.Cell().Element(HeaderCell).Text(name).Bold();
                });

                foreach (var row in table.Rows)
                {
                    for (int c = 0; c < table.Columns.Count; c++)
                    {
                        object? value = c < row.Length ? row[c] : null;
                        pdfTable.Cell().Element(BodyCell).Text(FormatForPdf(value));
                    }
                }
            });
        }

        private static IContainer HeaderCell(IContainer container) =>
            container.Background(Colors.Grey.Lighten3).Border(1)
                .BorderColor(Colors.Grey.Lighten1).Padding(4);

        private static IContainer BodyCell(IContainer container) =>
            container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(4);

        private static void Validate(ReportTable table)
        {
            ArgumentNullException.ThrowIfNull(table);

            if (table.Columns == null || table.Columns.Count == 0)
                throw new ArgumentException("The table must have at least one column.", nameof(table));

            table.Rows ??= new List<object?[]>();
        }

        private static string FormatForPdf(object? value)
        {
            return value switch
            {
                null => string.Empty,
                string text => text,
                bool flag => flag ? "Yes" : "No",
                DateTime date => date.TimeOfDay == TimeSpan.Zero
                    ? date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                    : date.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                DateOnly dateOnly => dateOnly.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                TimeOnly time => time.ToString("HH:mm", CultureInfo.InvariantCulture),
                decimal money => money.ToString("N2", CultureInfo.InvariantCulture),
                double number => number.ToString("N2", CultureInfo.InvariantCulture),
                float single => single.ToString("N2", CultureInfo.InvariantCulture),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            };
        }

        private static XLCellValue ToCellValue(object? value)
        {
            switch (value)
            {
                case null: return Blank.Value;
                case string text: return text;
                case bool flag: return flag;
                case int whole: return (double)whole;
                case long big: return (double)big;
                case double number: return number;
                case float single: return (double)single;
                case decimal money: return (double)money;
                case DateTime date: return date;
                case DateOnly dateOnly: return dateOnly.ToDateTime(TimeOnly.MinValue);
                case TimeOnly time: return time.ToTimeSpan();
                default: return value.ToString() ?? string.Empty;
            }
        }

        private static void ApplyNumberFormat(IXLCell cell, object? value)
        {
            switch (value)
            {
                case decimal:
                case double:
                case float:
                    cell.Style.NumberFormat.Format = "#,##0.00";
                    break;
                case DateTime:
                case DateOnly:
                    cell.Style.DateFormat.Format = "dd/MM/yyyy";
                    break;
                case TimeOnly:
                    cell.Style.DateFormat.Format = "HH:mm";
                    break;
            }
        }

        /// <summary>Excel sheet names: max 31 characters, none of [ ] : * ? / \</summary>
        private static string SafeSheetName(string title)
        {
            var invalid = new[] { '[', ']', ':', '*', '?', '/', '\\' };
            var cleaned = new string((title ?? string.Empty)
                .Where(ch => !invalid.Contains(ch)).ToArray()).Trim();

            if (cleaned.Length == 0) cleaned = "Report";
            return cleaned.Length > 31 ? cleaned[..31] : cleaned;
        }
    }
}
