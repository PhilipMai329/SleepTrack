using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion des crédits.</summary>
    public interface ICreditTransactionService
    {
        Task<int> GetBalanceAsync(string userId);

        Task<CreditSummaryDto> GetSummaryAsync(string userId, CreditPageQueryDto query);

        Task<CreditTransaction?> GrantWelcomeCreditsAsync(string userId);

        Task<CreditTransaction?> AddPurchaseAsync(string userId, int credits, string orderId);

        Task<CreditTransaction?> SpendAsync(string userId, int credits, string? referenceId = null);
    }
}
