using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace IdentityRbacVue.Services;

// Sezione "Smtp" della configurazione. La password non va scritta in appsettings.json:
// usare i user-secrets in sviluppo e le variabili d'ambiente (Smtp__Password) in produzione.
public class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? From { get; set; }
}

public interface IEmailService
{
    // Falso finche' nella configurazione mancano il server o il mittente.
    bool IsConfigured { get; }

    Task SendAsync(string destination, string subject, string htmlBody);
}

public class EmailService : IEmailService
{
    private readonly SmtpOptions _options;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<SmtpOptions> options, ILogger<EmailService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Host) && !string.IsNullOrWhiteSpace(_options.From);

    public async Task SendAsync(string destination, string subject, string htmlBody)
    {
        if (!IsConfigured)
        {
            _logger.LogWarning("SMTP non configurato: messaggio \"{Subject}\" non inviato.", subject);
            return;
        }

        using var client = new SmtpClient(_options.Host, _options.Port) { EnableSsl = _options.EnableSsl };
        if (!string.IsNullOrEmpty(_options.UserName))
        {
            client.Credentials = new NetworkCredential(_options.UserName, _options.Password);
        }
        using var mail = new MailMessage(_options.From!, destination)
        {
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        await client.SendMailAsync(mail);
    }
}
