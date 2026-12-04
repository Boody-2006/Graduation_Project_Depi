using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface INotificationPreferenceService
    {
        Task<bool> IsEnabledAsync(
            string userId,
            AppointmentNotificationEventType eventType,
            NotificationChannel channel,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NotificationPreferenceVM>> GetPreferencesAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<bool> UpdatePreferencesAsync(
            string userId,
            IReadOnlyList<NotificationPreferenceVM> preferences,
            CancellationToken cancellationToken = default);
    }
}