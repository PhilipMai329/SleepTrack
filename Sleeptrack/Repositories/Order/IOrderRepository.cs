using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux commandes.</summary>
    public interface IOrderRepository : IRepository<Order>
    {
        string NewId();

        Task<List<Order>> GetByUserAsync(string userId);

        Task<PagedList<Order>> GetPageByUserAsync(string userId, OrderStatus? status, PageRequest page);

        Task<Order?> GetByStripeSessionIdAsync(string stripeSessionId);

        Task<bool> TryMarkPaidAsync(string id);

        Task<bool> TryMarkFailedAsync(string id);
    }
}
