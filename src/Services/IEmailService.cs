namespace EventParkingSystem.Services;

public interface IEmailService
{
    Task SendEmailVerificationAsync(string toEmail, string fullName, string rawToken);
    Task SendPasswordResetAsync(string toEmail, string fullName, string rawToken);
}

/// <summary>
/// Console/log-based implementation so the project runs end-to-end without real SMTP creds.
/// Swap with an SmtpEmailService (using MailKit or System.Net.Mail) for production by
/// registering a different implementation in Program.cs.
/// </summary>
public class ConsoleEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<ConsoleEmailService> _logger;

    public ConsoleEmailService(IConfiguration config, ILogger<ConsoleEmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public Task SendEmailVerificationAsync(string toEmail, string fullName, string rawToken)
    {
        var baseUrl = _config["Email:FrontendBaseUrl"];
        var link = $"{baseUrl}/verify-email.html?token={rawToken}";
        _logger.LogInformation("[EMAIL] Verification link for {Email}: {Link}", toEmail, link);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string toEmail, string fullName, string rawToken)
    {
        var baseUrl = _config["Email:FrontendBaseUrl"];
        var link = $"{baseUrl}/reset-password.html?token={rawToken}";
        _logger.LogInformation("[EMAIL] Password reset link for {Email}: {Link}", toEmail, link);
        return Task.CompletedTask;
    }
}
