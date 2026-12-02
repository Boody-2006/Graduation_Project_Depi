using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface INotificationService
    {
        Task<bool> NotifyAppointmentEventAsync(
            AppointmentNotificationRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NotificationPushMessage>> GetMyNotificationsAsync(
            string userId,
            int take = 20,
            CancellationToken cancellationToken = default);

        Task<int> GetUnreadCountAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<bool> MarkAsReadAsync(
            int notificationId,
            string userId,
            CancellationToken cancellationToken = default);
    }
}