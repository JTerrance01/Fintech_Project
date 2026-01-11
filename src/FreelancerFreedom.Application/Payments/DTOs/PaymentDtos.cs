namespace FreelancerFreedom.Application.Payments.DTOs;

public record PaymentDto(
    Guid Id,
    Guid InvoiceId,
    string? StripePaymentIntentId,
    string? StripeChargeId,
    decimal GrossAmount,
    decimal StripeFee,
    decimal NetAmount,
    DateTime PaidAt,
    string? ReceiptUrl);

public record CreatePaymentIntentRequest(
    Guid InvoiceId);

public record CreatePaymentIntentResponse(
    string PaymentIntentId,
    string ClientSecret,
    decimal Amount,
    string Currency);

public record RecordPaymentRequest(
    Guid InvoiceId,
    string PaymentIntentId,
    string ChargeId,
    decimal GrossAmount,
    decimal StripeFee,
    string? ReceiptUrl);
