namespace MediCare.Data.Entities
{
    public class NotificationPreference
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string NotificationType { get; set; } = string.Empty;

        public bool EmailEnabled { get; set; } = true;

        public bool SmsEnabled { get; set; } = true;

        public bool InAppEnabled { get; set; } = true;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationUser User { get; set; } = null!;
    }
}