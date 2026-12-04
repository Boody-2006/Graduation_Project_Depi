using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces;

/// <summary>Provides administrator analytics and appointment list queries.</summary>
public interface IReportsService
{
    /// <summary>Builds report chart data for an optional inclusive date range.</summary>
    Task<ReportsViewModel> GetReportsAsync(DateTime? from, DateTime? through, CancellationToken cancellationToken = default);
    /// <summary>Lists appointments using the selected optional filters.</summary>
    Task<AdminAppointmentsViewModel> GetAppointmentsAsync(string? doctorId, string? status, DateTime? from, DateTime? through, CancellationToken cancellationToken = default);
}
