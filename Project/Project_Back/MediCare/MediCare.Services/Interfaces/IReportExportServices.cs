using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface IReportExportService
    {
        /// <summary>Builds a PDF (landscape when more than 5 columns).</summary>
        byte[] ExportToPdf(ReportTable table);

        /// <summary>Builds an .xlsx file with one sheet, bold header and filter.</summary>
        byte[] ExportToExcel(ReportTable table);
    }
    /// <summary>Content types to use when returning an exported file.</summary>
    public static class ReportContentTypes
    {
        public const string Pdf = "application/pdf";
        public const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    }

    /// <summary>Turns a ReportTable into a PDF or an Excel file.</summary>

}