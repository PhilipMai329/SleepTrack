namespace Sleeptrack.Services
{
    /// <summary>Vérification de la configuration de production.</summary>
    public static class ProductionConfigurationCheck
    {
        public static List<string> FindProblems(IConfiguration configuration, IHostEnvironment environment)
        {
            var problems = new List<string>();
            bool Missing(string key) => string.IsNullOrWhiteSpace(configuration[key]);

            var smtpHost = configuration["Email:Smtp:Host"];
            if (!string.IsNullOrWhiteSpace(smtpHost) && Missing("Email:FromAddress"))
            {
                problems.Add("Email:Smtp:Host est configuré sans Email:FromAddress : aucun courriel ne pourra partir.");
            }

            var stripeKey = configuration["Stripe:SecretKey"];
            if (!string.IsNullOrWhiteSpace(stripeKey) && Missing("Stripe:WebhookSecret"))
            {
                problems.Add("Stripe:SecretKey est configurée sans Stripe:WebhookSecret : les paiements ne seront jamais crédités.");
            }

            if (stripeKey?.StartsWith("sk_live_", StringComparison.Ordinal) == true)
            {
                problems.Add("Stripe:SecretKey est une clé de production (sk_live_) : le projet doit rester en mode test (sk_test_).");
            }

            if (environment.IsDevelopment())
            {
                return problems;
            }

            if (string.IsNullOrWhiteSpace(stripeKey))
            {
                problems.Add("Stripe:SecretKey n'est pas configurée : l'achat de crédits répond 503.");
            }

            if (string.IsNullOrWhiteSpace(smtpHost))
            {
                problems.Add("Email:Smtp:Host n'est pas configuré : les courriels sont écrits dans Email:PickupDirectory et n'arrivent pas dans les boîtes.");
            }

            return problems;
        }
    }
}
