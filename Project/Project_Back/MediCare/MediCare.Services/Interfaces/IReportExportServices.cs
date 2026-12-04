using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>Exports prepared analytics report tables to supported file formats.</summary>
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
        /// <summary>Gets the MIME content type for PDF documents.</summary>
        public const string Pdf = "application/pdf";
        /// <summary>Gets the MIME content type for Excel workbooks.</summary>
        public const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    }
}
