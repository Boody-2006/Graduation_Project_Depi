namespace MediCare.Services.ViewModels
{
    /// <summary>A simple table that can be exported to PDF or Excel.</summary>
    public class ReportTable
    {
        public string Title { get; set; } = "Report";

        /// <summary>Optional second line, e.g. the date range.</summary>
        public string? Subtitle { get; set; }

        public List<string> Columns { get; set; } = new();

        /// <summary>One value per column. Supported: string, int, long, double, decimal, bool, DateTime, DateOnly, TimeOnly, null.</summary>
        public List<object?[]> Rows { get; set; } = new();
    }
}