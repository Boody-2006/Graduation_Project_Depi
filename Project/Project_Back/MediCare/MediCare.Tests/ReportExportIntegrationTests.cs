using System.IO.Compression;
using System.Text;
using MediCare.Services.Implementations;
using MediCare.Services.ViewModels;

namespace MediCare.Tests;

/// <summary>Checks that report exports produce recognizable PDF and Excel files.</summary>
public sealed class ReportExportIntegrationTests
{
    /// <summary>Exports a report table with the PDF format signature.</summary>
    [Fact]
    public void ExportToPdf_ReturnsPdfDocument()
    {
        var bytes = new ReportExportService().ExportToPdf(CreateTable());

        Assert.True(bytes.Length > 5);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }

    /// <summary>Exports a report table as an Excel workbook containing its workbook entry.</summary>
    [Fact]
    public void ExportToExcel_ReturnsWorkbook()
    {
        var bytes = new ReportExportService().ExportToExcel(CreateTable());

        using var stream = new MemoryStream(bytes);
        using var workbook = new ZipArchive(stream, ZipArchiveMode.Read);
        Assert.Contains(workbook.Entries, entry => entry.FullName == "xl/workbook.xml");
    }

    private static ReportTable CreateTable() => new()
    {
        Title = "MediCare test report",
        Columns = ["Section", "Appointments", "Revenue"],
        Rows = [["Summary", 2, 150m]]
    };
}
