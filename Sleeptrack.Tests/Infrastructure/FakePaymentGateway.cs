using Sleeptrack.Services;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Fausse passerelle de paiement.</summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    public const string ValidSignature = "signature-de-test";

    public Task<CheckoutSession> CreateCheckoutSessionAsync(string orderId, string userId, decimal amountUsd,
        string productName, string successUrl, string cancelUrl)
    {
        var sessionId = "cs_test_" + orderId;
        return Task.FromResult(new CheckoutSession(sessionId, "https://checkout.stripe.test/" + sessionId));
    }

    public bool TryParseWebhookEvent(string json, string signatureHeader, out PaymentWebhookEvent? paymentEvent)
    {
        paymentEvent = null;
        if (signatureHeader != ValidSignature)
        {
            return false;
        }

        using var document = JsonDocument.Parse(json);
        var sessionId = document.RootElement.GetProperty("sessionId").GetString()!;
        paymentEvent = document.RootElement.GetProperty("outcome").GetString() switch
        {
            "paid" => new PaymentWebhookEvent(sessionId, PaymentOutcome.Paid),
            "failed" => new PaymentWebhookEvent(sessionId, PaymentOutcome.Failed),
            _ => null
        };
        return true;
    }
}
