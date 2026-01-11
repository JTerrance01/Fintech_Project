using System.Net;
using System.Net.Mail;
using FreelancerFreedom.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FreelancerFreedom.Infrastructure.Email;

public class EmailSettings
{
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 25;
    public string? SmtpUsername { get; set; }
    public string? SmtpPassword { get; set; }
    public bool EnableSsl { get; set; } = false;
    public string FromEmail { get; set; } = "noreply@freelancerfreedom.com";
    public string FromName { get; set; } = "Freelancer Freedom";
}

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendInvoiceEmailAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlBody,
        byte[] pdfAttachment,
        string pdfFileName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var message = new MailMessage();
            message.From = new MailAddress(_settings.FromEmail, _settings.FromName);
            message.To.Add(new MailAddress(toEmail, toName));
            message.Subject = subject;
            message.Body = htmlBody;
            message.IsBodyHtml = true;

            // Add PDF attachment
            using var pdfStream = new MemoryStream(pdfAttachment);
            var attachment = new Attachment(pdfStream, pdfFileName, "application/pdf");
            message.Attachments.Add(attachment);

            using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort);

            if (!string.IsNullOrEmpty(_settings.SmtpUsername))
            {
                client.Credentials = new NetworkCredential(_settings.SmtpUsername, _settings.SmtpPassword);
            }

            client.EnableSsl = _settings.EnableSsl;

            await client.SendMailAsync(message, cancellationToken);

            _logger.LogInformation("Invoice email sent successfully to {Email}", toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send invoice email to {Email}", toEmail);
            throw;
        }
    }
}

/// <summary>
/// Development email service that logs emails instead of sending them.
/// Use this during development when no SMTP server is configured.
/// </summary>
public class DevEmailService : IEmailService
{
    private readonly ILogger<DevEmailService> _logger;

    public DevEmailService(ILogger<DevEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendInvoiceEmailAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlBody,
        byte[] pdfAttachment,
        string pdfFileName,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "DEV EMAIL - To: {ToName} <{ToEmail}>, Subject: {Subject}, Attachment: {FileName} ({Size} bytes)",
            toName, toEmail, subject, pdfFileName, pdfAttachment.Length);

        _logger.LogDebug("Email body: {Body}", htmlBody);

        return Task.CompletedTask;
    }
}
