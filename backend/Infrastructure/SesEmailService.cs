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

        public Task SendPasswordResetEmailAsync(string email, string token)
        {
            var resetLink = $"{_configuration["Frontend:Url"]}/reset-password" +
                $"?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

            if (_environment.IsDevelopment())
            {
                _logger.LogInformation("Password reset link for {Email}: {ResetLink}", email, resetLink);
            }
            else
            {
                _logger.LogWarning("Email sending is not configured. Password reset email was not sent.");
            }

            return Task.CompletedTask;
        }
    }
}
