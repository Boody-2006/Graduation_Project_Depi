namespace MediCare.Services.ViewModels
{
    /// <summary>
    /// Represents a specialization's share of registered doctors for the Admin Dashboard breakdown.
    /// </summary>
    public class SpecializationBreakdownItem
    {
        public string Name { get; set; } = string.Empty;
        public int DoctorCount { get; set; }
        public int Percentage { get; set; }
    }

    /// <summary>
    /// Summary counters and lightweight clinic analytics for the Admin Home dashboard.
    /// </summary>
    public class AdminDashboardViewModel
    {
        public int TotalPatients { get; set; }
        public int ActivePatients { get; set; }
        public int BlockedPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int ApprovedDoctors { get; set; }
        public int PendingDoctors { get; set; }
        public int InactiveDoctors { get; set; }
        public int TodaysAppointments { get; set; }
        public int TotalSpecializations { get; set; }

        public int TotalAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int ConfirmedAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public decimal EstimatedRevenue { get; set; }
        public int CompletionRatePercent => TotalAppointments > 0
            ? (int)Math.Round(CompletedAppointments * 100.0 / TotalAppointments)
            : 0;

        public List<SpecializationBreakdownItem> SpecializationBreakdown { get; set; } = new();
        public List<DoctorApprovalItemViewModel> RecentPendingDoctors { get; set; } = new();

        public string ClinicName { get; set; } = "MediCare Clinic";
        public int DefaultSlotMinutes { get; set; } = 30;
        public int CancellationWindowHours { get; set; } = 24;
    }
}
