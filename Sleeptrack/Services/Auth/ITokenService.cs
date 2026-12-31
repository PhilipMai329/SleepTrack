using Sleeptrack.Models;

namespace Sleeptrack.Services
{
    public sealed record AccessToken(string Token, DateTime ExpiresAt);

    /// <summary>Contrat de création des jetons.</summary>
    public interface ITokenService
    {
        AccessToken CreateToken(User user);
    }
}
