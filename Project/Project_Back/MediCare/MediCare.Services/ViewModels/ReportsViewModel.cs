namespace MediCare.Services.ViewModels;

/// <summary>Contains filtered analytics and chart series for the administrator reports page.</summary>
public sealed class ReportsViewModel
{
    /// <summary>Start of the inclusive report date range.</summary>
    public DateTime? From { get; set; }
    /// <summary>End of the inclusive report date range.</summary>
    public DateTime? Through { get; set; }
    /// <summary>Labels for monthly appointments and revenue.</summary>
    public List<string> Months { get; set; } = [];
    /// <summary>Appointment counts by month and status.</summary>
    public Dictionary<string, List<int>> MonthlyStatus { get; set; } = new();
    /// <summary>Most frequently booked doctors.</summary>
    public List<ReportCountItem> PopularDoctors { get; set; } = [];
    /// <summary>Most frequently booked specializations.</summary>
    public List<ReportCountItem> PopularSpecializations { get; set; } = [];
    /// <summary>Patient counts by age group.</summary>
    public List<ReportCountItem> AgeGroups { get; set; } = [];
    /// <summary>Patient counts by recorded gender.</summary>
    public List<ReportCountItem> Genders { get; set; } = [];
    /// <summary>Revenue totals by appointment month, counting Done appointments only.</summary>
    public List<ReportAmountItem> RevenueByMonth { get; set; } = [];
    /// <summary>Revenue totals by doctor, counting Done appointments only.</summary>
    public List<ReportAmountItem> RevenueByDoctor { get; set; } = [];
    /// <summary>Total appointments in the selected range.</summary>
    public int TotalAppointments { get; set; }
    /// <summary>Total revenue in the selected range, from Done appointments only.</summary>
    public decimal TotalRevenue { get; set; }
}

/// <summary>A labeled integer statistic for report charts.</summary>
public sealed record ReportCountItem(string Label, int Count);

/// <summary>A labeled monetary statistic for report charts.</summary>
public sealed record ReportAmountItem(string Label, decimal Amount);
