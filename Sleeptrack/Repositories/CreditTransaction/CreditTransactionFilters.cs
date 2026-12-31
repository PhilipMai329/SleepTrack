using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Filtres des transactions de crédits.</summary>
    internal static class CreditTransactionFilters
    {
        private static readonly FilterDefinitionBuilder<CreditTransaction> Filter = Builders<CreditTransaction>.Filter;

        public static readonly SortDefinition<CreditTransaction> NewestFirst =
            Builders<CreditTransaction>.Sort.Descending(transaction => transaction.CreatedAt);

        public static FilterDefinition<CreditTransaction> Build(string? userId, CreditTransactionType? type,
            DateOnly? from, DateOnly? to)
        {
            var filter = Filter.Empty;
            if (!string.IsNullOrEmpty(userId))
            {
                filter &= ObjectId.TryParse(userId, out _)
                    ? Filter.Eq(transaction => transaction.UserId, userId)
                    : Filter.In("_id", Array.Empty<ObjectId>());
            }
            if (type != null)
            {
                filter &= Filter.Eq(transaction => transaction.Type, type.Value);
            }
            if (from != null)
            {
                filter &= Filter.Gte(transaction => transaction.CreatedAt, UtcDay.Start(from.Value));
            }
            if (to != null)
            {
                filter &= Filter.Lt(transaction => transaction.CreatedAt, UtcDay.EndExclusive(to.Value));
            }

            return filter;
        }
    }
}
