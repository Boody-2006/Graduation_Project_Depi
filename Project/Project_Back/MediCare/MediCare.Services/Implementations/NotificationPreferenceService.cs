
using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class NotificationPreferenceService
        : INotificationPreferenceService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<NotificationPreferenceService> _logger;

        public NotificationPreferenceService(
            ApplicationDbContext context,
            ILogger<NotificationPreferenceService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> IsEnabledAsync(
            string userId,
            AppointmentNotificationEventType eventType,
            NotificationChannel channel,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            if (!Enum.IsDefined(eventType) ||
                !Enum.IsDefined(channel))
                return false;

            var notificationType = eventType.ToString();

            var preference = await _context.NotificationPreferences
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.UserId == userId &&
                         p.NotificationType == notificationType,
                    cancellationToken);

            if (preference == null)
                return true;

            return channel switch
            {
                NotificationChannel.Email => preference.EmailEnabled,
                NotificationChannel.Sms => preference.SmsEnabled,
                NotificationChannel.InApp => preference.InAppEnabled,
                _ => false
            };
        }

        public async Task<IReadOnlyList<NotificationPreferenceVM>>
            GetPreferencesAsync(
                string userId,
                CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return Array.Empty<NotificationPreferenceVM>();

            var savedPreferences = await _context.NotificationPreferences
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .ToListAsync(cancellationToken);

            var results = new List<NotificationPreferenceVM>();

            foreach (var eventType in
                     Enum.GetValues<AppointmentNotificationEventType>())
            {
                var saved = savedPreferences.FirstOrDefault(
                    p => p.NotificationType == eventType.ToString());

                results.Add(new NotificationPreferenceVM
                {
                    EventType = eventType,
                    EmailEnabled = saved?.EmailEnabled ?? true,
                    SmsEnabled = saved?.SmsEnabled ?? true,
                    InAppEnabled = saved?.InAppEnabled ?? true
                });
            }

            return results;
        }

        public async Task<bool> UpdatePreferencesAsync(
            string userId,
            IReadOnlyList<NotificationPreferenceVM> preferences,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                preferences == null)
                return false;

            var validEvents =
                Enum.GetValues<AppointmentNotificationEventType>();

            var eventTypes = preferences
                .Select(p => p.EventType)
                .ToList();

            if (preferences.Count != validEvents.Length ||
                eventTypes.Distinct().Count() != validEvents.Length ||
                eventTypes.Any(e => !Enum.IsDefined(e)))
            {
                return false;
            }

            try
            {
                var userExists = await _context.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Id == userId, cancellationToken);

                if (!userExists)
                    return false;

                var savedPreferences = await _context.NotificationPreferences
                    .Where(p => p.UserId == userId)
                    .ToListAsync(cancellationToken);

                foreach (var model in preferences)
                {
                    var notificationType = model.EventType.ToString();

                    var saved = savedPreferences.FirstOrDefault(
                        p => p.NotificationType == notificationType);

                    if (saved == null)
                    {
                        saved = new NotificationPreference
                        {
                            UserId = userId,
                            NotificationType = notificationType
                        };

                        _context.NotificationPreferences.Add(saved);
                    }

                    saved.EmailEnabled = model.EmailEnabled;
                    saved.SmsEnabled = model.SmsEnabled;
                    saved.InAppEnabled = model.InAppEnabled;
                    saved.UpdatedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync(cancellationToken);

                return true;
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(
                    exception,
                    "Database error updating notification preferences for {UserId}.",
                    userId);

                _context.ChangeTracker.Clear();
                return false;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Error updating notification preferences for {UserId}.",
                    userId);

                _context.ChangeTracker.Clear();
                return false;
            }
        }
    }
}
