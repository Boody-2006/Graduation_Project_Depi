using System.Text.Json;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// Manages global clinic settings persisted safely in App_Data/clinic-settings.json.
    /// </summary>
    public class ClinicSettingsService : IClinicSettingsService
    {
        private static readonly SemaphoreSlim FileLock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
        private readonly string _settingsFilePath;
        private readonly ILogger<ClinicSettingsService> _logger;

        /// <summary>Initializes a new instance of <see cref="ClinicSettingsService"/>.</summary>
        public ClinicSettingsService(ILogger<ClinicSettingsService> logger)
        {
            _logger = logger;
            var appDataDir = Path.Combine(Directory.GetCurrentDirectory(), "App_Data");
            Directory.CreateDirectory(appDataDir);
            _settingsFilePath = Path.Combine(appDataDir, "clinic-settings.json");
        }

        /// <inheritdoc />
        public async Task<ClinicSettingsViewModel> GetSettingsAsync(CancellationToken cancellationToken = default)
        {
            await FileLock.WaitAsync(cancellationToken);
            try
            {
                if (!File.Exists(_settingsFilePath))
                {
                    return new ClinicSettingsViewModel
                    {
                        ClinicName = "MediCare Clinic",
                        PhoneNumber = "+20 100 000 0000",
                        Address = "Cairo, Egypt",
                        DefaultSlotMinutes = 30,
                        CancellationWindowHours = 24
                    };
                }

                var json = await File.ReadAllTextAsync(_settingsFilePath, cancellationToken);
                var settings = JsonSerializer.Deserialize<ClinicSettingsViewModel>(json, JsonOptions);
                return settings ?? new ClinicSettingsViewModel();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read clinic settings from {Path}. Returning defaults.", _settingsFilePath);
                return new ClinicSettingsViewModel();
            }
            finally
            {
                FileLock.Release();
            }
        }

        /// <inheritdoc />
        public async Task<(bool Success, string Message)> UpdateSettingsAsync(ClinicSettingsViewModel model, CancellationToken cancellationToken = default)
        {
            await FileLock.WaitAsync(cancellationToken);
            try
            {
                var sanitized = new ClinicSettingsViewModel
                {
                    ClinicName = model.ClinicName.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    Address = model.Address.Trim(),
                    DefaultSlotMinutes = model.DefaultSlotMinutes,
                    CancellationWindowHours = model.CancellationWindowHours
                };

                var json = JsonSerializer.Serialize(sanitized, JsonOptions);
                await File.WriteAllTextAsync(_settingsFilePath, json, cancellationToken);

                _logger.LogInformation(
                    "Admin updated clinic settings: Name='{Name}', DefaultSlotMinutes={Slot}, CancellationWindowHours={Cancel}.",
                    sanitized.ClinicName, sanitized.DefaultSlotMinutes, sanitized.CancellationWindowHours);

                return (true, "Clinic settings saved successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save clinic settings to {Path}.", _settingsFilePath);
                return (false, "An error occurred while saving clinic settings.");
            }
            finally
            {
                FileLock.Release();
            }
        }
    }
}
