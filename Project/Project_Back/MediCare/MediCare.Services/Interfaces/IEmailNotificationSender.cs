namespace MediCare.Services.Interfaces
{
    public interface IEmailNotificationSender
    {
        Task SendAsync(
            string recipientUserId,
            string subject,
            string message,
            CancellationToken cancellationToken = default);
    }
}