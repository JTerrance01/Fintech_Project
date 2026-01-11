namespace FreelancerFreedom.Core.Interfaces;

public interface IPdfService
{
    Task<byte[]> GenerateInvoicePdfAsync(Guid invoiceId, CancellationToken cancellationToken = default);
}
