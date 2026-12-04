using System.Net;
using System.Net.Mail;
using MediCare.Data.Entities;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Web.Services
{
    public sealed class GmailSmtpEmailNotificationSender : IEmailNotificationSender
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly string _gmailAddress;
        private readonly string _appPassword;
        private readonly string _fromName;
        private readonly ILogger<GmailSmtpEmailNotificationSender> _logger;

        public GmailSmtpEmailNotificationSender(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<GmailSmtpEmailNotificationSender> logger)
        {
            _userManager = userManager;
            _logger = logger;

            _gmailAddress = configuration["Gmail:Address"] ?? string.Empty;
            _appPassword = configuration["Gmail:AppPassword"] ?? string.Empty;
            _fromName = configuration["Gmail:FromName"] ?? "MediCare";

            if (string.IsNullOrWhiteSpace(_gmailAddress) ||
                string.IsNullOrWhiteSpace(_appPassword))
            {
                throw new InvalidOperationException(
                    "Gmail:Address and Gmail:AppPassword must be configured.");
            }
        }

        public async Task SendAsync(
            string recipientUserId,
            string subject,
            string message,
            CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(recipientUserId);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
            {
                throw new InvalidOperationException(
                    $"No email address was found for user '{recipientUserId}'.");
            }

            using var mail = new MailMessage
            {
                From = new MailAddress(_gmailAddress, _fromName),
                Subject = subject,
                Body = message,
                IsBodyHtml = false
            };

            mail.To.Add(new MailAddress(user.Email, user.FirstName));

            using var smtpClient = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(_gmailAddress, _appPassword)
            };

            await smtpClient.SendMailAsync(mail, cancellationToken);

            _logger.LogInformation(
                "Gmail SMTP accepted an email for user {UserId}.",
                recipientUserId);
        }
    }
}