using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace Sleeptrack.Services
{
    /// <summary>Paiement avec Stripe.</summary>
    public class StripePaymentGateway : IPaymentGateway
    {
        private readonly StripeOptions _options;
        private readonly ILogger<StripePaymentGateway> _logger;

        public StripePaymentGateway(IOptions<StripeOptions> options, ILogger<StripePaymentGateway> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task<CheckoutSession> CreateCheckoutSessionAsync(string orderId, string userId, decimal amountUsd,
            string productName, string successUrl, string cancelUrl)
        {
            if (string.IsNullOrWhiteSpace(_options.SecretKey))
            {
                throw new PaymentUnavailableException("La clé Stripe:SecretKey n'est pas configurée.");
            }

            var options = new SessionCreateOptions
            {
                Mode = "payment",
                ClientReferenceId = orderId,
                SuccessUrl = successUrl,
                CancelUrl = cancelUrl,
                LineItems =
                [
                    new SessionLineItemOptions
                    {
                        Quantity = 1,
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "usd",
                            UnitAmount = (long)Math.Round(amountUsd * 100),
                            ProductData = new SessionLineItemPriceDataProductDataOptions { Name = productName }
                        }
                    }
                ],
                Metadata = new Dictionary<string, string>
                {
                    ["orderId"] = orderId,
                    ["userId"] = userId
                }
            };

            var service = new SessionService(new StripeClient(_options.SecretKey));
            var session = await service.CreateAsync(options);
            return new CheckoutSession(session.Id, session.Url);
        }

        public bool TryParseWebhookEvent(string json, string signatureHeader, out PaymentWebhookEvent? paymentEvent)
        {
            paymentEvent = null;

            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(json, signatureHeader, _options.WebhookSecret,
                    throwOnApiVersionMismatch: false);
            }
            catch (StripeException exception)
            {
                _logger.LogWarning(exception, "Webhook Stripe refusé : signature invalide.");
                return false;
            }

            if (stripeEvent.Data.Object is not Session session)
            {
                return true;
            }

            paymentEvent = stripeEvent.Type switch
            {
                EventTypes.CheckoutSessionCompleted when session.PaymentStatus == "paid"
                    => new PaymentWebhookEvent(session.Id, PaymentOutcome.Paid),
                EventTypes.CheckoutSessionAsyncPaymentSucceeded
                    => new PaymentWebhookEvent(session.Id, PaymentOutcome.Paid),
                EventTypes.CheckoutSessionExpired or EventTypes.CheckoutSessionAsyncPaymentFailed
                    => new PaymentWebhookEvent(session.Id, PaymentOutcome.Failed),
                _ => null
            };
            return true;
        }
    }
}
