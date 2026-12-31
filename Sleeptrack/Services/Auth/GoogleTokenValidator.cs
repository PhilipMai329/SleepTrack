using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Sleeptrack.Services
{
    /// <summary>Vérification des jetons Google.</summary>
    public sealed class GoogleTokenValidator : IGoogleTokenValidator
    {
        private const string MetadataAddress = "https://accounts.google.com/.well-known/openid-configuration";
        private static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];

        private readonly GoogleAuthOptions _options;
        private readonly ILogger<GoogleTokenValidator> _logger;
        private readonly ConfigurationManager<OpenIdConnectConfiguration> _configuration;
        private readonly JsonWebTokenHandler _handler = new();

        public GoogleTokenValidator(IOptions<GoogleAuthOptions> options, ILogger<GoogleTokenValidator> logger)
        {
            _options = options.Value;
            _logger = logger;
            _configuration = new ConfigurationManager<OpenIdConnectConfiguration>(MetadataAddress,
                new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = true });
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ClientId);

        public string ClientId => (_options.ClientId ?? "").Trim();

        public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(idToken))
            {
                return null;
            }

            try
            {
                var metadata = await _configuration.GetConfigurationAsync(cancellationToken);
                var result = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
                {
                    ValidIssuers = Issuers,
                    ValidAudience = ClientId,
                    IssuerSigningKeys = metadata.SigningKeys,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromMinutes(2)
                });
                if (!result.IsValid)
                {
                    _logger.LogWarning("Jeton Google refusé ({ErrorType}).", result.Exception?.GetType().Name);
                    return null;
                }

                string? Claim(string name) => result.Claims.TryGetValue(name, out var value) ? value?.ToString() : null;
                var subject = Claim("sub");
                var email = Claim("email");
                if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
                {
                    return null;
                }

                var verified = string.Equals(Claim("email_verified"), "true", StringComparison.OrdinalIgnoreCase);
                return new GoogleIdentity(subject, email.Trim().ToLowerInvariant(), verified);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning("Vérification du jeton Google impossible ({ErrorType}).", exception.GetType().Name);
                return null;
            }
        }
    }
}
