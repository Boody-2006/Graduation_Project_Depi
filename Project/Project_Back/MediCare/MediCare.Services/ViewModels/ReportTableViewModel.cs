namespace MediCare.Services.ViewModels
{
    /// <summary>A simple table that can be exported to PDF or Excel.</summary>
    public class ReportTable
    {
        /// <summary>Gets or sets the report title.</summary>
        public string Title { get; set; } = "Report";

        /// <summary>Gets or sets an optional subtitle, such as the selected date range.</summary>
        public string? Subtitle { get; set; }

        /// <summary>Gets or sets the column headings in display order.</summary>
        public List<string> Columns { get; set; } = new();

        /// <summary>One value per column. Supported: string, int, long, double, decimal, bool, DateTime, DateOnly, TimeOnly, null.</summary>
        public List<object?[]> Rows { get; set; } = new();
    }
}
