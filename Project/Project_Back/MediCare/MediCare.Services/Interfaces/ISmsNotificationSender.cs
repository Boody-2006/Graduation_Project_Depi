namespace MediCare.Services.Interfaces
{
    public interface ISmsNotificationSender
    {
        Task SendAsync(
            string recipientUserId,
            string message,
            CancellationToken cancellationToken = default);
    }
}