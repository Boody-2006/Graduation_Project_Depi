using MediCare.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class FakeEmailNotificationSender : IEmailNotificationSender
    {
        private readonly ILogger<FakeEmailNotificationSender> _logger;

        public FakeEmailNotificationSender(
            ILogger<FakeEmailNotificationSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(
            string recipientUserId,
            string subject,
            string message,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "[FAKE EMAIL] Recipient user: {UserId}; Subject: {Subject}; Message: {Message}",
                recipientUserId,
                subject,
                message);

            return Task.CompletedTask;
        }
    }
}