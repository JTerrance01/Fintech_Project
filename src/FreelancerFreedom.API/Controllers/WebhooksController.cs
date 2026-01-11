using FreelancerFreedom.Application.Payments.Commands;
using FreelancerFreedom.Application.Payments.DTOs;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Events;

namespace FreelancerFreedom.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IStripeService _stripeService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        IMediator mediator,
        IStripeService stripeService,
        IConfiguration configuration,
        ILogger<WebhooksController> logger)
    {
        _mediator = mediator;
        _stripeService = stripeService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Handle Stripe webhook events
    /// </summary>
    [HttpPost("stripe")]
    public async Task<IActionResult> HandleStripeWebhook(CancellationToken cancellationToken)
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync(cancellationToken);
        var webhookSecret = _configuration["Stripe:WebhookSecret"];

        if (string.IsNullOrEmpty(webhookSecret))
        {
            _logger.LogError("Stripe:WebhookSecret is not configured");
            return StatusCode(500, "Webhook secret not configured");
        }

        Event stripeEvent;

        try
        {
            var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();

            if (string.IsNullOrEmpty(signatureHeader))
            {
                _logger.LogWarning("Missing Stripe-Signature header");
                return BadRequest("Missing Stripe-Signature header");
            }

            stripeEvent = EventUtility.ConstructEvent(json, signatureHeader, webhookSecret);
        }
        catch (StripeException ex)
        {
            _logger.LogWarning(ex, "Invalid Stripe webhook signature");
            return BadRequest("Invalid signature");
        }

        _logger.LogInformation("Received Stripe event: {EventType}", stripeEvent.Type);

        try
        {
            switch (stripeEvent.Type)
            {
                case EventTypes.PaymentIntentSucceeded:
                    await HandlePaymentIntentSucceeded(stripeEvent, cancellationToken);
                    break;

                case EventTypes.PaymentIntentPaymentFailed:
                    await HandlePaymentIntentFailed(stripeEvent, cancellationToken);
                    break;

                default:
                    _logger.LogInformation("Unhandled Stripe event type: {EventType}", stripeEvent.Type);
                    break;
            }
        }
        catch (NotFoundException ex)
        {
            // Invoice not found - no point in retrying
            _logger.LogWarning(ex, "Resource not found for Stripe event {EventId}", stripeEvent.Id);
            return Ok();
        }
        catch (DomainException ex)
        {
            // Domain/business errors - don't retry
            _logger.LogWarning(ex, "Domain error processing Stripe event {EventId}", stripeEvent.Id);
            return Ok();
        }
        catch (Exception ex)
        {
            // Transient errors - let Stripe retry
            _logger.LogError(ex, "Error processing Stripe event {EventId}", stripeEvent.Id);
            return StatusCode(500);
        }

        return Ok();
    }

    private async Task HandlePaymentIntentSucceeded(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;

        if (paymentIntent == null)
        {
            _logger.LogWarning("Could not parse PaymentIntent from event");
            return;
        }

        // Extract invoice ID from metadata
        if (!paymentIntent.Metadata.TryGetValue("invoiceId", out var invoiceIdString) ||
            !Guid.TryParse(invoiceIdString, out var invoiceId))
        {
            _logger.LogWarning("PaymentIntent {PaymentIntentId} missing invoiceId metadata", paymentIntent.Id);
            return;
        }

        // Get the latest charge
        var chargeId = paymentIntent.LatestChargeId;
        decimal grossAmount = paymentIntent.AmountReceived / 100m;
        decimal stripeFee = 0;
        string? receiptUrl = null;

        // Get charge details (fee info and receipt URL) in a single call
        if (!string.IsNullOrEmpty(chargeId))
        {
            var chargeDetails = await _stripeService.GetChargeDetailsAsync(chargeId);
            if (chargeDetails != null)
            {
                stripeFee = chargeDetails.Fee;
                receiptUrl = chargeDetails.ReceiptUrl;
            }
        }

        // Record the payment
        var request = new RecordPaymentRequest(
            invoiceId,
            paymentIntent.Id,
            chargeId ?? string.Empty,
            grossAmount,
            stripeFee,
            receiptUrl);

        try
        {
            await _mediator.Send(new RecordPaymentCommand(request), cancellationToken);
            _logger.LogInformation("Payment recorded for invoice {InvoiceId}", invoiceId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to record payment for invoice {InvoiceId}", invoiceId);
            throw;
        }
    }

    private Task HandlePaymentIntentFailed(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;

        if (paymentIntent == null)
        {
            _logger.LogWarning("Could not parse PaymentIntent from failed event");
            return Task.CompletedTask;
        }

        // Log the failure for monitoring
        if (paymentIntent.Metadata.TryGetValue("invoiceId", out var invoiceIdString))
        {
            _logger.LogWarning(
                "Payment failed for invoice {InvoiceId}, PaymentIntent {PaymentIntentId}, LastError: {Error}",
                invoiceIdString,
                paymentIntent.Id,
                paymentIntent.LastPaymentError?.Message ?? "Unknown error");
        }

        return Task.CompletedTask;
    }
}
