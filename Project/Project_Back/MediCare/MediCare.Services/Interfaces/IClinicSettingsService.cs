using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    /// <summary>
    /// Service for reading and updating global clinic settings.
    /// </summary>
    public interface IClinicSettingsService
    {
        /// <summary>Retrieves the current clinic settings.</summary>
        Task<ClinicSettingsViewModel> GetSettingsAsync(CancellationToken cancellationToken = default);

        /// <summary>Updates and persists the clinic settings.</summary>
        Task<(bool Success, string Message)> UpdateSettingsAsync(ClinicSettingsViewModel model, CancellationToken cancellationToken = default);
    }
}
