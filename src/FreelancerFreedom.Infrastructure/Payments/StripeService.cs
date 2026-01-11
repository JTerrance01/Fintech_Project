using FreelancerFreedom.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Stripe;

namespace FreelancerFreedom.Infrastructure.Payments;

public class StripeService : IStripeService
{
    private readonly PaymentIntentService _paymentIntentService;
    private readonly ChargeService _chargeService;
    private readonly BalanceTransactionService _balanceTransactionService;

    public StripeService(IConfiguration configuration)
    {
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

    public async Task<BalanceTransactionResult?> GetBalanceTransactionAsync(string chargeId)
    {
        try
        {
            var charge = await _chargeService.GetAsync(chargeId);

            if (string.IsNullOrEmpty(charge.BalanceTransactionId))
            {
                return null;
            }

            var balanceTransaction = await _balanceTransactionService.GetAsync(charge.BalanceTransactionId);

            return new BalanceTransactionResult(
                balanceTransaction.Amount / 100m, // Convert from cents
                balanceTransaction.Fee / 100m,
                balanceTransaction.Net / 100m,
                balanceTransaction.Currency);
        }
        catch
        {
            return null;
        }
    }
}
