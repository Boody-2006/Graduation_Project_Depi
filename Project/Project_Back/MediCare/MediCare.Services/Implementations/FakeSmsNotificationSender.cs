using MediCare.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class FakeSmsNotificationSender : ISmsNotificationSender
    {
        private readonly ILogger<FakeSmsNotificationSender> _logger;

        public FakeSmsNotificationSender(
            ILogger<FakeSmsNotificationSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(
            string recipientUserId,
            string message,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "[FAKE SMS] Recipient user: {UserId}; Message: {Message}",
                recipientUserId,
                message);

            return Task.CompletedTask;
        }
    }
}