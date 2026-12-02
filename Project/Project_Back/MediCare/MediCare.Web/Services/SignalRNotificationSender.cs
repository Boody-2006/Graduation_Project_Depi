using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using MediCare.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Services
{
    public class SignalRNotificationSender : INotificationRealtimeSender
    {
        private readonly IHubContext<NotificationHub> _hubContext;

        public SignalRNotificationSender(
            IHubContext<NotificationHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task SendToUserAsync(
            string userId,
            NotificationPushMessage notification,
            CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients
                .User(userId)
                .SendAsync("ReceiveNotification", notification, cancellationToken);
        }
    }
}