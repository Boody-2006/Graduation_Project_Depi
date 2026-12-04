using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>
    /// Service for Admin approval, rejection, profile editing, specialization updates, and activation management of doctors.
    /// </summary>
    public interface IAdminDoctorService
    {
        /// <summary>Retrieves doctors grouped by approval status (Pending, Approved, Rejected).</summary>
        Task<AdminDoctorsListViewModel> GetDoctorsForApprovalAsync(CancellationToken cancellationToken = default);

        /// <summary>Approves a pending or rejected doctor account.</summary>
        Task<(bool Success, string Message)> ApproveDoctorAsync(string doctorId, CancellationToken cancellationToken = default);

        /// <summary>Rejects a pending doctor account with a mandatory reason.</summary>
        Task<(bool Success, string Message)> RejectDoctorAsync(string doctorId, string reason, CancellationToken cancellationToken = default);

        /// <summary>Lists all doctors with optional search, status, and specialization filters.</summary>
        Task<AdminManageDoctorsViewModel> GetAllDoctorsAsync(string? searchTerm = null, string statusFilter = "all", int? specializationId = null, CancellationToken cancellationToken = default);

        /// <summary>Loads a doctor's profile and specialization list for editing.</summary>
        Task<AdminEditDoctorViewModel?> GetDoctorForEditAsync(string doctorId, CancellationToken cancellationToken = default);

        /// <summary>Updates a doctor's profile details and specialization.</summary>
        Task<(bool Success, string Message)> UpdateDoctorAsync(AdminEditDoctorViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Activates or deactivates a doctor account using ApplicationUser.IsActive.</summary>
        Task<(bool Success, string Message)> ToggleDoctorActiveAsync(string doctorId, CancellationToken cancellationToken = default);
    }
}
