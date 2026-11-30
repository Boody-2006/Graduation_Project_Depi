namespace MediCare.Services.ViewModels
{
    public class AppointmentNotificationRequest
    {
        public string RecipientUserId { get; set; } = string.Empty;

        public int AppointmentId { get; set; }

        public AppointmentNotificationEventType EventType { get; set; }

        public string PatientName { get; set; } = string.Empty;

        public string DoctorName { get; set; } = string.Empty;

        public DateTime AppointmentDate { get; set; }

        public TimeSpan StartTime { get; set; }

        public string? Reason { get; set; }

        public DateTime? PreviousAppointmentDate { get; set; }

        public TimeSpan? PreviousStartTime { get; set; }
    }
}