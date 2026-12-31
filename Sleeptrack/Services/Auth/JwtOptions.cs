using Microsoft.IdentityModel.Tokens;

namespace Sleeptrack.Services
{
    /// <summary>Réglages des jetons JWT.</summary>
    public sealed class JwtOptions
    {
        public string Issuer { get; init; } = "Sleeptrack";
        public string Audience { get; init; } = "Sleeptrack";
        public int LifetimeMinutes { get; init; } = 480;
        public SecurityKey SigningKey { get; init; } = null!;
    }
}
