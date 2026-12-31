namespace Sleeptrack.Services
{
    public sealed record CheckoutSession(string Id, string Url);

    public enum PaymentOutcome
    {
        Paid,
        Failed
    }

    public sealed record PaymentWebhookEvent(string SessionId, PaymentOutcome Outcome);

    public class PaymentUnavailableException : Exception
    {
        public PaymentUnavailableException(string message) : base(message)
        {
        }
    }

    /// <summary>Contrat du fournisseur de paiement.</summary>
    public interface IPaymentGateway
    {
        Task<CheckoutSession> CreateCheckoutSessionAsync(string orderId, string userId, decimal amountUsd,
            string productName, string successUrl, string cancelUrl);

        bool TryParseWebhookEvent(string json, string signatureHeader, out PaymentWebhookEvent? paymentEvent);
    }
}
