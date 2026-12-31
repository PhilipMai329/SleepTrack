using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux crédits.</summary>
    public interface ICreditTransactionRepository : IRepository<CreditTransaction>
    {
        Task<int> GetBalanceAsync(string userId);

        Task<List<CreditTransaction>> GetByUserAsync(string userId);

        Task<PagedList<CreditTransaction>> GetPageByUserAsync(string userId, CreditTransactionType? type, PageRequest page);

        Task<CreditTransaction?> AddAsync(string userId, CreditTransactionType type, int signedAmount,
            string? referenceId = null);
    }
}
