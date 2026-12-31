using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat des requêtes de l'administration.</summary>
    public interface IAdminUserRepository
    {
        Task<PagedList<User>> GetUsersPageAsync(UserSearch search, PageRequest page);

        Task<Dictionary<string, int>> GetBalancesAsync(IReadOnlyCollection<string> userIds);

        Task<Dictionary<string, int>> GetReportCountsAsync(IReadOnlyCollection<string> userIds);

        Task<Dictionary<string, string>> GetEmailsAsync(IReadOnlyCollection<string> userIds);

        Task<User?> FindByIdAsync(string userId);

        Task<bool> SetRoleAsync(string userId, string role);

        Task<bool> SetLockoutEndAsync(string userId, DateTime? lockoutEnd);

        Task<PagedList<CreditTransaction>> GetTransactionsPageAsync(string? userId, CreditTransactionType? type,
            DateOnly? from, DateOnly? to, PageRequest page);

        Task<PagedList<Report>> GetReportsPageAsync(string? userId, DateOnly? from, DateOnly? to, PageRequest page);
    }
}
