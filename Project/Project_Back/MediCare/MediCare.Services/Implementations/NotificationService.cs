using MediCare.Data.UnitOfWork;
using MediCare.Services.Factories;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationRealtimeSender _realtimeSender;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            IUnitOfWork unitOfWork,
            INotificationRealtimeSender realtimeSender,
            ILogger<NotificationService> logger)
        {
            _unitOfWork = unitOfWork;
            _realtimeSender = realtimeSender;
            _logger = logger;
        }

        public async Task NotifyAppointmentEventAsync(
            AppointmentNotificationRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (request is null)
                {
                    throw new ArgumentNullException(nameof(request));
                }

                if (string.IsNullOrWhiteSpace(request.RecipientUserId))
                {
                    throw new ArgumentException(
                        "A recipient user ID is required.",
                        nameof(request));
                }

                if (request.AppointmentId <= 0)
                {
                    throw new ArgumentException(
                        "A valid appointment ID is required.",
                        nameof(request));
                }

                var entity =
                    NotificationFactory.CreateAppointmentNotification(request);

                await _unitOfWork.Notifications.AddAsync(
                    entity,
                    cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var pushMessage = MapToPushMessage(entity);

                await _realtimeSender.SendToUserAsync(
                    entity.UserId,
                    pushMessage,
                    cancellationToken);
            }
            catch (Exception exception)
            {
                // Notification failures must not make a saved appointment
                // appear to have failed.
                _logger.LogError(
                    exception,
                    "Could not send appointment notification for appointment {AppointmentId}.",
                    request?.AppointmentId);
            }
        }

        public async Task<IReadOnlyList<NotificationPushMessage>>
            GetMyNotificationsAsync(
                string userId,
                int take = 20,
                CancellationToken cancellationToken = default)
        {
            EnsureUserId(userId);

            var notifications =
                await _unitOfWork.Notifications.GetByUserIdAsync(
                    userId,
                    take,
                    cancellationToken);

            return notifications
                .Select(MapToPushMessage)
                .ToList();
        }

        public Task<int> GetUnreadCountAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            EnsureUserId(userId);

            return _unitOfWork.Notifications.GetUnreadCountAsync(
                userId,
                cancellationToken);
        }

        public async Task<bool> MarkAsReadAsync(
            int notificationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            EnsureUserId(userId);

            var found = await _unitOfWork.Notifications.MarkAsReadAsync(
                notificationId,
                userId,
                cancellationToken);

            if (!found)
            {
                return false;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static NotificationPushMessage MapToPushMessage(
            MediCare.Data.Entities.Notification notification)
        {
            return new NotificationPushMessage
            {
                Id = notification.Id,
                Title = notification.Title,
                Message = notification.Message,
                Type = notification.Type,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
                AppointmentId = notification.AppointmentId
            };
        }

        private static void EnsureUserId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException(
                    "A user ID is required.",
                    nameof(userId));
            }
        }
    }
}