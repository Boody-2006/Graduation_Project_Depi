namespace MediCare.Services.ViewModels
{
    public class NotificationPushMessage
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? AppointmentId { get; set; }
    }
}