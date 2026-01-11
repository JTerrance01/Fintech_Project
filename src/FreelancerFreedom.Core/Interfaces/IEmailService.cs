namespace FreelancerFreedom.Core.Interfaces;

public interface IEmailService
{
    Task SendInvoiceEmailAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlBody,
        byte[] pdfAttachment,
        string pdfFileName,
        CancellationToken cancellationToken = default);
}
