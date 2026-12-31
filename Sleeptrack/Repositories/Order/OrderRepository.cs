using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux commandes.</summary>
    public class OrderRepository : MongoRepository<Order>, IOrderRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<Order> Filter = Builders<Order>.Filter;

        public OrderRepository(MongoDbContext context) : base(context.Orders)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateUniqueIndexAsync(Builders<Order>.IndexKeys.Ascending(order => order.StripeSessionId),
                "ux_orders_stripe_session");
            await CreateIndexAsync(Builders<Order>.IndexKeys.Ascending(order => order.UserId).Descending(order => order.CreatedAt),
                "ix_orders_user_created");
            await CreateIndexAsync(Builders<Order>.IndexKeys.Ascending(order => order.UserId).Ascending(order => order.Status)
                .Descending(order => order.CreatedAt), "ix_orders_user_status_created");
        }

        public string NewId() => ObjectId.GenerateNewId().ToString();

        public async Task<List<Order>> GetByUserAsync(string userId)
        {
            return await Collection.Find(Filter.Eq(order => order.UserId, userId))
                .SortByDescending(order => order.CreatedAt)
                .ToListAsync();
        }

        public Task<PagedList<Order>> GetPageByUserAsync(string userId, OrderStatus? status, PageRequest page)
        {
            var filter = Filter.Eq(order => order.UserId, userId);
            if (status != null)
            {
                filter &= Filter.Eq(order => order.Status, status.Value);
            }

            return FindPageAsync(filter, Builders<Order>.Sort.Descending(order => order.CreatedAt), page);
        }

        public async Task<Order?> GetByStripeSessionIdAsync(string stripeSessionId)
        {
            return await Collection.Find(Filter.Eq(order => order.StripeSessionId, stripeSessionId)).FirstOrDefaultAsync();
        }

        public async Task<bool> TryMarkPaidAsync(string id)
        {
            var result = await Collection.UpdateOneAsync(
                Filter.Eq(order => order.Id, id) & Filter.Ne(order => order.Status, OrderStatus.Paid),
                Builders<Order>.Update.Set(order => order.Status, OrderStatus.Paid));
            return result.ModifiedCount == 1;
        }

        public async Task<bool> TryMarkFailedAsync(string id)
        {
            var result = await Collection.UpdateOneAsync(
                Filter.Eq(order => order.Id, id) & Filter.Eq(order => order.Status, OrderStatus.Pending),
                Builders<Order>.Update.Set(order => order.Status, OrderStatus.Failed));
            return result.ModifiedCount == 1;
        }
    }
}
