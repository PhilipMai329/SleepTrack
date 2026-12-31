using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux comptes.</summary>
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> FindByEmailAsync(string email);

        Task<Dictionary<string, string>> GetEmailsByIdsAsync(IReadOnlyCollection<string> ids);

        Task<bool> UpdateRoleAsync(string id, string role);

        Task<bool> UpdatePasswordAsync(string id, string passwordHash, string securityStamp);

        Task<bool> UpdateLoginAttemptsAsync(string id, int failedLoginCount, DateTime? loginBlockedUntil);

        Task<bool> UpdateTwoFactorAsync(string id, TwoFactorSettings settings);
    }
}
