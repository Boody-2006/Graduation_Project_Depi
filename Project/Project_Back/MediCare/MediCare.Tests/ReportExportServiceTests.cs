using System.Text;
using ClosedXML.Excel;
using MediCare.Services.Implementations;
using MediCare.Services.ViewModels;
using Xunit;

namespace MediCare.Tests
{
    /// <summary>The export service must return valid PDF and Excel files.</summary>
    public class ReportExportServiceTests
    {
        private readonly ReportExportService _service = new();

        private static ReportTable SampleTable() => new()
        {
            Title = "Monthly Revenue",
            Subtitle = "Jan - Jun 2026",
            Columns = new List<string> { "Doctor", "Appointments", "Revenue", "Date" },
            Rows = new List<object?[]>
            {
                new object?[] { "Dr. Ahmed", 12, 3600.5m, new DateTime(2026, 6, 1) },
                new object?[] { "Dr. Mona", 8, 3200m, null }
            }
        };

        [Fact]
        public void Pdf_StartsWithThePdfSignature()
        {
            var bytes = _service.ExportToPdf(SampleTable());

            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }

        [Fact]
        public void Pdf_WithoutRows_StillWorks()
        {
            var table = SampleTable();
            table.Rows.Clear();

            Assert.Equal("%PDF-", Encoding.ASCII.GetString(_service.ExportToPdf(table), 0, 5));
        }

        [Fact]
        public void Excel_OpensAndContainsTheData()
        {
            var bytes = _service.ExportToExcel(SampleTable());

            Assert.Equal("PK", Encoding.ASCII.GetString(bytes, 0, 2));

            using var workbook = new XLWorkbook(new MemoryStream(bytes));
            var sheet = workbook.Worksheet(1);

            Assert.Equal("Monthly Revenue", sheet.Cell(1, 1).GetString());
            Assert.Equal("Doctor", sheet.Cell(4, 1).GetString());
            Assert.Equal("Dr. Ahmed", sheet.Cell(5, 1).GetString());
            Assert.Equal(12d, sheet.Cell(5, 2).GetDouble());
            Assert.Equal(3600.5d, sheet.Cell(5, 3).GetDouble());
        }

        [Fact]
        public void TableWithoutColumns_IsRejected()
        {
            var table = new ReportTable { Title = "Empty" };

            Assert.Throws<ArgumentException>(() => _service.ExportToPdf(table));
            Assert.Throws<ArgumentException>(() => _service.ExportToExcel(table));
        }
    }
}