using MediCare.Data.Entities;
using MediCare.Services.ViewModels;

namespace MediCare.Services.Factories
{
    public static class NotificationFactory
    {
        public static Notification CreateAppointmentNotification(
            AppointmentNotificationRequest request)
        {
            var (title, message) = request.EventType switch
            {
                AppointmentNotificationEventType.Booked =>
                    ("New appointment request",
                     $"{request.PatientName} requested an appointment with you on {FormatSlot(request.AppointmentDate, request.StartTime)}."),

                AppointmentNotificationEventType.Confirmed =>
                    ("Appointment confirmed",
                     $"Your appointment with Dr. {request.DoctorName} is confirmed for {FormatSlot(request.AppointmentDate, request.StartTime)}."),

                AppointmentNotificationEventType.Rejected =>
                    ("Appointment rejected",
                     $"Your appointment request with Dr. {request.DoctorName} was rejected. {FormatReason(request.Reason)}"),

                AppointmentNotificationEventType.Cancelled =>
                    ("Appointment cancelled",
                     $"The appointment with Dr. {request.DoctorName} on {FormatSlot(request.AppointmentDate, request.StartTime)} was cancelled. {FormatReason(request.Reason)}"),

                AppointmentNotificationEventType.Rescheduled =>
                    ("Appointment rescheduled",
                     $"The appointment with Dr. {request.DoctorName} moved from {FormatPreviousSlot(request)} to {FormatSlot(request.AppointmentDate, request.StartTime)}."),

                AppointmentNotificationEventType.Reminder =>
                    ("Appointment reminder",
                     $"Reminder: your appointment with Dr. {request.DoctorName} is on {FormatSlot(request.AppointmentDate, request.StartTime)}."),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(request.EventType),
                    request.EventType,
                    "Unsupported appointment notification event.")
            };

            return new Notification
            {
                UserId = request.RecipientUserId,
                AppointmentId = request.AppointmentId,
                Title = title,
                Message = message.Trim(),
                Type = request.EventType.ToString(),
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
        }

        private static string FormatSlot(DateTime date, TimeSpan time)
        {
            return $"{date:dd/MM/yyyy} at {time:hh\\:mm}";
        }

        private static string FormatPreviousSlot(
            AppointmentNotificationRequest request)
        {
            if (request.PreviousAppointmentDate is not DateTime date ||
                request.PreviousStartTime is not TimeSpan time)
            {
                return "the previous time";
            }

            return FormatSlot(date, time);
        }

        private static string FormatReason(string? reason)
        {
            return string.IsNullOrWhiteSpace(reason)
                ? string.Empty
                : $"Reason: {reason.Trim()}";
        }
    }
}