namespace Sleeptrack.Services
{
    /// <summary>Réglages de Stripe.</summary>
    public class StripeOptions
    {
        public string SecretKey { get; set; } = "";
        public string WebhookSecret { get; set; } = "";

        public string SuccessUrl { get; set; } = "http://localhost:5173/credits?paiement=reussi";
        public string CancelUrl { get; set; } = "http://localhost:5173/credits?paiement=annule";
    }
}
