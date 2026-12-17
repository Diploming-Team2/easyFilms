using Amazon;
using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;

namespace backend.Infrastructure
{
    public class SesEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<SesEmailService> _logger;

        public SesEmailService(
            IConfiguration configuration,
            IWebHostEnvironment environment,
            ILogger<SesEmailService> logger)
        {
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
        }

        public Task SendEmailConfirmationAsync(string email, string token)
        {
            var confirmLink = $"{_configuration["Frontend:Url"]?.TrimEnd('/')}/confirm-email" +
                $"?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

            var subject = "Confirm your EasyFilms email";
            var htmlBody = $"""
                <h2>Welcome to EasyFilms!</h2>
                <p>Please confirm your email by clicking the link below:</p>
                <p><a href="{confirmLink}">Confirm Email</a></p>
                """;

            return SendEmailAsync(email, subject, htmlBody, confirmLink);
        }

        public Task SendPasswordResetEmailAsync(string email, string token)
        {
            var resetLink = $"{_configuration["Frontend:Url"]?.TrimEnd('/')}/reset-password" +
                $"?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

            var subject = "Reset your EasyFilms password";
            var htmlBody = $"""
                <h2>Password Reset</h2>
                <p>Click the link below to reset your password:</p>
                <p><a href="{resetLink}">Reset Password</a></p>
                """;

            return SendEmailAsync(email, subject, htmlBody, resetLink);
        }

        private async Task SendEmailAsync(string toEmail, string subject, string htmlBody, string debugLink)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogInformation("{Subject} link for {Email}: {Link}", subject, toEmail, debugLink);
                return;
            }

            var fromEmail = _configuration["Ses:FromEmail"];
            if (string.IsNullOrWhiteSpace(fromEmail))
            {
                _logger.LogWarning("Ses:FromEmail is not configured. Email '{Subject}' to {Email} was not sent.", subject, toEmail);
                return;
            }

            var regionName = _configuration["Ses:Region"] ?? "eu-central-1";
            using var client = new AmazonSimpleEmailServiceClient(RegionEndpoint.GetBySystemName(regionName));

            var request = new SendEmailRequest
            {
                Source = fromEmail,
                Destination = new Destination { ToAddresses = new List<string> { toEmail } },
                Message = new Message
                {
                    Subject = new Content(subject),
                    Body = new Body
                    {
                        Html = new Content { Charset = "UTF-8", Data = htmlBody }
                    }
                }
            };

            await client.SendEmailAsync(request);
        }
    }
}