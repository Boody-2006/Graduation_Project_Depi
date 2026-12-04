namespace MediCare.Services.ViewModels
{
    public class NotificationPreferenceVM
    {
        public AppointmentNotificationEventType EventType { get; set; }

        public bool SmsEnabled { get; set; } = true;

        public bool EmailEnabled { get; set; } = true;

        public bool InAppEnabled { get; set; } = true;
    }
}