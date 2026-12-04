using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>
    /// Service for aggregating summary counters and overview data for the Admin Home dashboard.
    /// </summary>
    public interface IAdminDashboardService
    {
        /// <summary>Retrieves counts of patients, doctors, pending doctors, today's appointments, and specializations.</summary>
        Task<AdminDashboardViewModel> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
    }
}
