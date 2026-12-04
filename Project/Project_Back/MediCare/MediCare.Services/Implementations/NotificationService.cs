
using MediCare.Data.Entities;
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
        private readonly INotificationPreferenceService _preferenceService;
        private readonly INotificationRealtimeSender _realtimeSender;
        private readonly IEmailNotificationSender _emailSender;
        private readonly ISmsNotificationSender _smsSender;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            IUnitOfWork unitOfWork,
            INotificationPreferenceService preferenceService,
            INotificationRealtimeSender realtimeSender,
            IEmailNotificationSender emailSender,
            ISmsNotificationSender smsSender,
            ILogger<NotificationService> logger)
        {
            _unitOfWork = unitOfWork;
            _preferenceService = preferenceService;
            _realtimeSender = realtimeSender;
            _emailSender = emailSender;
            _smsSender = smsSender;
            _logger = logger;
        }

        public async Task<bool> NotifyAppointmentEventAsync(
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

                var userId = request.RecipientUserId;
                var eventType = request.EventType;

                var inAppEnabled = await _preferenceService.IsEnabledAsync(
                    userId,
                    eventType,
                    NotificationChannel.InApp,
                    cancellationToken);

                var emailEnabled = await _preferenceService.IsEnabledAsync(
                    userId,
                    eventType,
                    NotificationChannel.Email,
                    cancellationToken);

                var smsEnabled = await _preferenceService.IsEnabledAsync(
                    userId,
                    eventType,
                    NotificationChannel.Sms,
                    cancellationToken);

                if (!inAppEnabled && !emailEnabled && !smsEnabled)
                {
                    _logger.LogInformation(
                        "All notification channels are disabled for user {UserId} and event {EventType}.",
                        userId,
                        eventType);

                    return true;
                }

                if (inAppEnabled)
                {
                    await _unitOfWork.Notifications.AddAsync(
                        entity,
                        cancellationToken);

                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    await SendRealtimeSafelyAsync(
                        entity,
                        cancellationToken);
                }

                if (emailEnabled)
                {
                    await SendEmailSafelyAsync(
                        entity,
                        cancellationToken);
                }

                if (smsEnabled)
                {
                    await SendSmsSafelyAsync(
                        entity,
                        cancellationToken);
                }

                return true;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Could not process notification for appointment {AppointmentId}.",
                    request?.AppointmentId);

                return false;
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

        private async Task SendEmailSafelyAsync(
            Notification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                await _emailSender.SendAsync(
                    notification.UserId,
                    notification.Title,
                    notification.Message,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Email notification failed for appointment {AppointmentId} and user {UserId}.",
                    notification.AppointmentId,
                    notification.UserId);
            }
        }

        private async Task SendSmsSafelyAsync(
            Notification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                await _smsSender.SendAsync(
                    notification.UserId,
                    $"{notification.Title}: {notification.Message}",
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "SMS notification failed for appointment {AppointmentId} and user {UserId}.",
                    notification.AppointmentId,
                    notification.UserId);
            }
        }

        private async Task SendRealtimeSafelyAsync(
            Notification notification,
            CancellationToken cancellationToken)
        {
            try
            {
                await _realtimeSender.SendToUserAsync(
                    notification.UserId,
                    MapToPushMessage(notification),
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Saved notification {NotificationId} for appointment {AppointmentId}, but realtime delivery failed.",
                    notification.Id,
                    notification.AppointmentId);
            }
        }

        private static NotificationPushMessage MapToPushMessage(
            Notification notification)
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
