using FreelancerFreedom.Application.Payments.Commands;
using FreelancerFreedom.Application.Payments.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.Payments;

public class GetPaymentByInvoiceQueryHandler : IRequestHandler<GetPaymentByInvoiceQuery, PaymentDto?>
{
    private readonly ApplicationDbContext _context;

    public GetPaymentByInvoiceQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentDto?> Handle(GetPaymentByInvoiceQuery request, CancellationToken cancellationToken)
    {
        var payment = await _context.Payments
            .Where(p => p.InvoiceId == request.InvoiceId)
            .Select(p => new PaymentDto(
                p.Id,
                p.InvoiceId,
                p.StripePaymentIntentId,
                p.StripeChargeId,
                p.GrossAmount,
                p.StripeFee,
                p.GrossAmount - p.StripeFee,
                p.PaidAt,
                p.ReceiptUrl))
            .FirstOrDefaultAsync(cancellationToken);

        return payment;
    }
}

public class CreatePaymentIntentCommandHandler : IRequestHandler<CreatePaymentIntentCommand, CreatePaymentIntentResponse>
{
    private readonly ApplicationDbContext _context;
    private readonly IStripeService _stripeService;

    public CreatePaymentIntentCommandHandler(ApplicationDbContext context, IStripeService stripeService)
    {
        _context = context;
        _stripeService = stripeService;
    }

    public async Task<CreatePaymentIntentResponse> Handle(CreatePaymentIntentCommand command, CancellationToken cancellationToken)
    {
        var invoiceId = command.Request.InvoiceId;

        // Use IgnoreQueryFilters to allow public access
        var invoice = await _context.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.Id == invoiceId)
            .Select(i => new { i.Id, i.Status, i.Total })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        // Validate invoice is in a payable state
        if (invoice.Status == InvoiceStatus.Paid)
        {
            throw new DomainException("This invoice has already been paid.");
        }

        if (invoice.Status == InvoiceStatus.Cancelled)
        {
            throw new DomainException("This invoice has been cancelled.");
        }

        if (invoice.Status == InvoiceStatus.Draft)
        {
            throw new DomainException("This invoice is still in draft status and cannot be paid.");
        }

        // Create PaymentIntent with Stripe
        var result = await _stripeService.CreatePaymentIntentAsync(invoiceId, invoice.Total);

        return new CreatePaymentIntentResponse(
            result.PaymentIntentId,
            result.ClientSecret,
            invoice.Total,
            "usd");
    }
}

public class RecordPaymentCommandHandler : IRequestHandler<RecordPaymentCommand, PaymentDto>
{
    private readonly ApplicationDbContext _context;

    public RecordPaymentCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentDto> Handle(RecordPaymentCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        // Use IgnoreQueryFilters for webhook processing (cross-tenant)
        var invoice = await _context.Invoices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Id == request.InvoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", request.InvoiceId);

        // Check for existing payment (by both InvoiceId and PaymentIntentId for idempotency)
        var existingPayment = await _context.Payments
            .FirstOrDefaultAsync(p =>
                p.InvoiceId == request.InvoiceId ||
                p.StripePaymentIntentId == request.PaymentIntentId,
                cancellationToken);

        if (existingPayment != null)
        {
            // If same PaymentIntent, this is a webhook retry - return existing payment
            if (existingPayment.StripePaymentIntentId == request.PaymentIntentId)
            {
                return new PaymentDto(
                    existingPayment.Id,
                    existingPayment.InvoiceId,
                    existingPayment.StripePaymentIntentId,
                    existingPayment.StripeChargeId,
                    existingPayment.GrossAmount,
                    existingPayment.StripeFee,
                    existingPayment.NetAmount,
                    existingPayment.PaidAt,
                    existingPayment.ReceiptUrl);
            }
            throw new DomainException("Payment already recorded for this invoice.");
        }

        // Create payment record
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            InvoiceId = request.InvoiceId,
            StripePaymentIntentId = request.PaymentIntentId,
            StripeChargeId = request.ChargeId,
            GrossAmount = request.GrossAmount,
            StripeFee = request.StripeFee,
            PaidAt = DateTime.UtcNow,
            ReceiptUrl = request.ReceiptUrl
        };

        // Update invoice status
        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidDate = payment.PaidAt;
        invoice.UpdatedAt = DateTime.UtcNow;

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentDto(
            payment.Id,
            payment.InvoiceId,
            payment.StripePaymentIntentId,
            payment.StripeChargeId,
            payment.GrossAmount,
            payment.StripeFee,
            payment.NetAmount,
            payment.PaidAt,
            payment.ReceiptUrl);
    }
}
