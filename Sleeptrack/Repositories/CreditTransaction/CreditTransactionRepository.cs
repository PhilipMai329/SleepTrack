using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux crédits.</summary>
    public class CreditTransactionRepository : MongoRepository<CreditTransaction>, ICreditTransactionRepository, IIndexedRepository
    {
        private readonly IMongoCollection<CreditBalance> _balances;

        public CreditTransactionRepository(MongoDbContext context) : base(context.CreditTransactions)
        {
            _balances = context.CreditBalances;
        }

        public async Task EnsureIndexesAsync()
        {
            try
            {
                await Collection.Indexes.CreateOneAsync(new CreateIndexModel<CreditTransaction>(
                    Builders<CreditTransaction>.IndexKeys
                        .Ascending(transaction => transaction.Type)
                        .Ascending(transaction => transaction.ReferenceId),
                    new CreateIndexOptions<CreditTransaction>
                    {
                        Unique = true,
                        Name = "ux_credit_transactions_type_reference",
                        PartialFilterExpression = Builders<CreditTransaction>.Filter.Type(
                            transaction => transaction.ReferenceId, BsonType.ObjectId)
                    }));
            }
            catch (MongoCommandException exception) when (exception.Code == 11000)
            {
                throw new DuplicateKeyException(
                    "Index ux_credit_transactions_type_reference impossible : la collection contient déjà des doublons.",
                    exception);
            }

            await CreateIndexAsync(Builders<CreditTransaction>.IndexKeys
                .Ascending(transaction => transaction.UserId).Descending(transaction => transaction.CreatedAt),
                "ix_credit_transactions_user_created");
            await CreateIndexAsync(Builders<CreditTransaction>.IndexKeys
                .Ascending(transaction => transaction.UserId).Ascending(transaction => transaction.Type)
                .Descending(transaction => transaction.CreatedAt), "ix_credit_transactions_user_type_created");
            await CreateIndexAsync(Builders<CreditTransaction>.IndexKeys
                .Ascending(transaction => transaction.Type).Descending(transaction => transaction.CreatedAt),
                "ix_credit_transactions_type_created");
            await CreateIndexAsync(Builders<CreditTransaction>.IndexKeys.Descending(transaction => transaction.CreatedAt),
                "ix_credit_transactions_created");
        }

        public async Task<int> GetBalanceAsync(string userId)
        {
            var balance = await _balances.Find(ByUser(userId)).FirstOrDefaultAsync();
            return balance?.Balance ?? await SumAsync(userId);
        }

        public async Task<List<CreditTransaction>> GetByUserAsync(string userId)
        {
            return await Collection.Find(Builders<CreditTransaction>.Filter.Eq(transaction => transaction.UserId, userId))
                .SortByDescending(transaction => transaction.CreatedAt)
                .ToListAsync();
        }

        public Task<PagedList<CreditTransaction>> GetPageByUserAsync(string userId, CreditTransactionType? type, PageRequest page)
        {
            var filter = CreditTransactionFilters.Build(userId, type, from: null, to: null);
            return FindPageAsync(filter, CreditTransactionFilters.NewestFirst, page);
        }

        public async Task<CreditTransaction?> AddAsync(string userId, CreditTransactionType type, int signedAmount,
            string? referenceId = null)
        {
            if (signedAmount == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(signedAmount), "Une transaction doit modifier le solde.");
            }

            if (type == CreditTransactionType.FreeGrant && await HasWelcomeGrantAsync(userId))
            {
                return null;
            }

            if (referenceId != null && await HasReferenceAsync(type, referenceId))
            {
                return null;
            }

            await EnsureBalanceAsync(userId);

            var filter = ByUser(userId);
            if (signedAmount < 0)
            {
                filter &= Builders<CreditBalance>.Filter.Gte(balance => balance.Balance, -signedAmount);
            }

            var updated = await _balances.FindOneAndUpdateAsync(
                filter,
                Builders<CreditBalance>.Update.Inc(balance => balance.Balance, signedAmount),
                new FindOneAndUpdateOptions<CreditBalance> { ReturnDocument = ReturnDocument.After });
            if (updated == null)
            {
                return null;
            }

            var transaction = new CreditTransaction
            {
                UserId = userId,
                Type = type,
                Amount = signedAmount,
                Balance = updated.Balance,
                ReferenceId = referenceId,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await Collection.InsertOneAsync(transaction);
            }
            catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                await _balances.UpdateOneAsync(ByUser(userId),
                    Builders<CreditBalance>.Update.Inc(balance => balance.Balance, -signedAmount));
                return null;
            }
            catch
            {
                await _balances.UpdateOneAsync(ByUser(userId),
                    Builders<CreditBalance>.Update.Inc(balance => balance.Balance, -signedAmount));
                throw;
            }

            return transaction;
        }

        private async Task EnsureBalanceAsync(string userId)
        {
            if (await _balances.Find(ByUser(userId)).AnyAsync())
            {
                return;
            }

            try
            {
                await _balances.InsertOneAsync(new CreditBalance { UserId = userId, Balance = await SumAsync(userId) });
            }
            catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
            }
        }

        private async Task<int> SumAsync(string userId)
        {
            var amounts = await Collection
                .Find(Builders<CreditTransaction>.Filter.Eq(transaction => transaction.UserId, userId))
                .Project(transaction => transaction.Amount)
                .ToListAsync();
            return amounts.Sum();
        }

        private Task<bool> HasWelcomeGrantAsync(string userId)
        {
            var filter = Builders<CreditTransaction>.Filter.Eq(transaction => transaction.UserId, userId)
                & Builders<CreditTransaction>.Filter.Eq(transaction => transaction.Type, CreditTransactionType.FreeGrant);
            return Collection.Find(filter).AnyAsync();
        }

        private Task<bool> HasReferenceAsync(CreditTransactionType type, string referenceId)
        {
            var filter = Builders<CreditTransaction>.Filter.Eq(transaction => transaction.Type, type)
                & Builders<CreditTransaction>.Filter.Eq(transaction => transaction.ReferenceId, referenceId);
            return Collection.Find(filter).AnyAsync();
        }

        private static FilterDefinition<CreditBalance> ByUser(string userId)
        {
            return Builders<CreditBalance>.Filter.Eq(balance => balance.UserId, userId);
        }
    }
}
