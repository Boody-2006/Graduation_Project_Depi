using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using MediCare.Services.Interfaces;
using MediCare.Services.ViewModels;

namespace MediCare.Web.Services
{
    public sealed class ReminderBackgroundService : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan ReminderWindow = TimeSpan.FromHours(24);
        private static readonly TimeZoneInfo AppointmentTimeZone = ResolveAppointmentTimeZone();

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReminderBackgroundService> _logger;

        public ReminderBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<ReminderBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation("Appointment reminder background service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SendDueRemindersAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "An error occurred while processing appointment reminders.");
                }

                try
                {
                    await Task.Delay(CheckInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation("Appointment reminder background service stopped.");
        }

        private async Task SendDueRemindersAsync(
            CancellationToken cancellationToken)
        {
            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                AppointmentTimeZone);

            var reminderDeadline = now.Add(ReminderWindow);

            using var scope = _scopeFactory.CreateScope();

            var unitOfWork =
                scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var notificationService =
                scope.ServiceProvider.GetRequiredService<INotificationService>();

            var appointments =
                await unitOfWork.Appointments.GetConfirmedWithoutReminderAsync(
                    now,
                    reminderDeadline,
                    cancellationToken);

            foreach (var appointment in appointments)
            {
                var appointmentDateTime = DateTime.SpecifyKind(
                    appointment.AppointmentDate.Date.Add(
                        appointment.StartTime.ToTimeSpan()),
                    DateTimeKind.Unspecified);

                // Send once when the appointment falls within the next 24 hours.
                if (appointmentDateTime <= now ||
                    appointmentDateTime > reminderDeadline)
                {
                    continue;
                }

                try
                {
                    var patientUser = appointment.Patient?.User;
                    var doctorUser = appointment.Doctor?.User;

                    var notificationSent =
                        await notificationService.NotifyAppointmentEventAsync(
                            new AppointmentNotificationRequest
                            {
                                RecipientUserId = appointment.PatientId,
                                AppointmentId = appointment.Id,
                                EventType = AppointmentNotificationEventType.Reminder,
                                PatientName = patientUser == null
                                    ? string.Empty
                                    : $"{patientUser.FirstName} {patientUser.LastName}".Trim(),
                                DoctorName = doctorUser == null
                                    ? "your doctor"
                                    : $"{doctorUser.FirstName} {doctorUser.LastName}".Trim(),
                                AppointmentDate = appointment.AppointmentDate,
                                StartTime = appointment.StartTime.ToTimeSpan()
                            },
                            cancellationToken);

                    if (!notificationSent)
                    {
                        _logger.LogWarning(
                            "Reminder was not sent for appointment {AppointmentId}; it will be retried.",
                            appointment.Id);

                        continue;
                    }

                    appointment.ReminderSentAt = DateTime.UtcNow;

                    await unitOfWork.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation(
                        "Reminder sent for appointment {AppointmentId} to patient {PatientId}.",
                        appointment.Id,
                        appointment.PatientId);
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
                        "Could not send reminder for appointment {AppointmentId}.",
                        appointment.Id);
                }
            }
        }

        private static TimeZoneInfo ResolveAppointmentTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
            }
            catch (TimeZoneNotFoundException)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
                }
                catch (TimeZoneNotFoundException)
                {
                    return TimeZoneInfo.Local;
                }
            }
        }
    }
}