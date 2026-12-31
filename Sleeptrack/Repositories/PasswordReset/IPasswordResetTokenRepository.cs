using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux jetons de réinitialisation.</summary>
    public interface IPasswordResetTokenRepository : IRepository<PasswordResetToken>
    {
        Task<PasswordResetToken?> ConsumeAsync(string tokenHash, DateTime utcNow);

        Task<PasswordResetToken?> FindValidAsync(string tokenHash, DateTime utcNow);

        Task DeleteForUserAsync(string userId);
    }
}
