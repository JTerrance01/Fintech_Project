using MediatR;
using FreelancerFreedom.Application.Payments.DTOs;

namespace FreelancerFreedom.Application.Payments.Commands;

// Query to get payment by invoice
public record GetPaymentByInvoiceQuery(Guid InvoiceId) : IRequest<PaymentDto?>;

// Create a PaymentIntent for Stripe (called from public page)
public record CreatePaymentIntentCommand(CreatePaymentIntentRequest Request) : IRequest<CreatePaymentIntentResponse>;

// Record a successful payment (called from webhook)
public record RecordPaymentCommand(RecordPaymentRequest Request) : IRequest<PaymentDto>;
