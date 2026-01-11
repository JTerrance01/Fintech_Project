using FreelancerFreedom.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;

namespace FreelancerFreedom.Infrastructure.Payments;

public class StripeService : IStripeService
{
    private readonly PaymentIntentService _paymentIntentService;
    private readonly ChargeService _chargeService;
    private readonly BalanceTransactionService _balanceTransactionService;
    private readonly ILogger<StripeService> _logger;

    public StripeService(IConfiguration configuration, ILogger<StripeService> logger)
    {
        _logger = logger;

        var secretKey = configuration["Stripe:SecretKey"]
            ?? throw new InvalidOperationException("Stripe:SecretKey is not configured");

        StripeConfiguration.ApiKey = secretKey;

        _paymentIntentService = new PaymentIntentService();
        _chargeService = new ChargeService();
        _balanceTransactionService = new BalanceTransactionService();
    }

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(Guid invoiceId, decimal amount, string currency = "usd")
    {
        var options = new PaymentIntentCreateOptions
        {
            Amount = (long)(amount * 100), // Stripe uses cents
            Currency = currency,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true,
            },
            Metadata = new Dictionary<string, string>
            {
                { "invoiceId", invoiceId.ToString() }
            }
        };

        var paymentIntent = await _paymentIntentService.CreateAsync(options);

        return new PaymentIntentResult(
            paymentIntent.Id,
            paymentIntent.ClientSecret,
            paymentIntent.Status);
    }

    public async Task<ChargeDetailsResult?> GetChargeDetailsAsync(string chargeId)
    {
        try
        {
            var charge = await _chargeService.GetAsync(chargeId);

            decimal fee = 0;
            decimal net = charge.Amount / 100m;

            if (!string.IsNullOrEmpty(charge.BalanceTransactionId))
            {
                var balanceTransaction = await _balanceTransactionService.GetAsync(charge.BalanceTransactionId);
                fee = balanceTransaction.Fee / 100m;
                net = balanceTransaction.Net / 100m;
            }

            return new ChargeDetailsResult(
                charge.Amount / 100m, // Convert from cents
                fee,
                net,
                charge.Currency,
                charge.ReceiptUrl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get charge details for charge {ChargeId}", chargeId);
            return null;
        }
    }
}
