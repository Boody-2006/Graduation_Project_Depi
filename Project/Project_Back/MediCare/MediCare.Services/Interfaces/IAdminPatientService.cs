using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>
    /// Service for Admin management of patient accounts and access control (block/unblock via IsActive).
    /// </summary>
    public interface IAdminPatientService
    {
        /// <summary>Lists patients with optional search by name/email/phone and active/blocked filter.</summary>
        Task<AdminManagePatientsViewModel> GetPatientsAsync(string? searchTerm = null, string statusFilter = "all", CancellationToken cancellationToken = default);

        /// <summary>Toggles a patient's IsActive flag to block or unblock login access.</summary>
        Task<(bool Success, string Message)> TogglePatientActiveAsync(string patientId, CancellationToken cancellationToken = default);
    }
}
