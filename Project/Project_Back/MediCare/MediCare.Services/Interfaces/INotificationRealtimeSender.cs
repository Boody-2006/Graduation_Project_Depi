using MediCare.Services.ViewModels;

namespace MediCare.Services.Interfaces
{
    public interface INotificationRealtimeSender
    {
        Task SendToUserAsync(
            string userId,
            NotificationPushMessage notification,
            CancellationToken cancellationToken = default);
    }
}