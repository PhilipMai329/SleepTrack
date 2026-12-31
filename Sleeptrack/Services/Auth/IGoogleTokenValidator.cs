namespace Sleeptrack.Services
{
    public sealed record GoogleIdentity(string Subject, string Email, bool EmailVerified);

    /// <summary>Contrat de vérification des jetons Google.</summary>
    public interface IGoogleTokenValidator
    {
        bool IsConfigured { get; }

        string ClientId { get; }

        Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
    }
}
