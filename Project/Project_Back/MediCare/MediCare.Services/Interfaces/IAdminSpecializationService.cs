using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>
    /// Service for Admin CRUD management of medical specializations.
    /// </summary>
    public interface IAdminSpecializationService
    {
        /// <summary>Lists all specializations along with the number of doctors assigned to each.</summary>
        Task<AdminSpecializationsViewModel> GetAllAsync(CancellationToken cancellationToken = default);

        /// <summary>Loads a single specialization for editing.</summary>
        Task<SpecializationFormViewModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>Creates a new medical specialization.</summary>
        Task<(bool Success, string Message)> CreateAsync(SpecializationFormViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Updates an existing medical specialization.</summary>
        Task<(bool Success, string Message)> UpdateAsync(SpecializationFormViewModel model, CancellationToken cancellationToken = default);

        /// <summary>Deletes a specialization only if no doctor is assigned to it.</summary>
        Task<(bool Success, string Message)> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
