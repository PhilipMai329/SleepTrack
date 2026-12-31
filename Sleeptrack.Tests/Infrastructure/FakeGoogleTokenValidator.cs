using Sleeptrack.Services;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Faux validateur de jeton Google.</summary>
public class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    public bool IsConfigured { get; set; } = true;

    public string ClientId => "client-de-test.apps.googleusercontent.com";

    public static string Token(string subject, string email, bool emailVerified = true) =>
        $"google:{subject}:{email}:{(emailVerified ? "true" : "false")}";

    public Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        var parts = idToken.Split(':');
        if (!IsConfigured || parts.Length != 4 || parts[0] != "google")
        {
            return Task.FromResult<GoogleIdentity?>(null);
        }

        return Task.FromResult<GoogleIdentity?>(new GoogleIdentity(parts[1], parts[2].ToLowerInvariant(), parts[3] == "true"));
    }
}
