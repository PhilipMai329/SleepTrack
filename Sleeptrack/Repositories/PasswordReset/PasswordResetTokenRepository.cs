using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux jetons de réinitialisation.</summary>
    public class PasswordResetTokenRepository : MongoRepository<PasswordResetToken>, IPasswordResetTokenRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<PasswordResetToken> Filter = Builders<PasswordResetToken>.Filter;

        public PasswordResetTokenRepository(MongoDbContext context) : base(context.PasswordResetTokens)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateUniqueIndexAsync(Builders<PasswordResetToken>.IndexKeys.Ascending(token => token.TokenHash),
                "ux_password_reset_tokens_hash");

            await Collection.Indexes.CreateOneAsync(new CreateIndexModel<PasswordResetToken>(
                Builders<PasswordResetToken>.IndexKeys.Ascending(token => token.ExpiresAt),
                new CreateIndexOptions { ExpireAfter = TimeSpan.Zero, Name = "ttl_password_reset_tokens_expires" }));
        }

        public async Task<PasswordResetToken?> ConsumeAsync(string tokenHash, DateTime utcNow)
        {
            return await Collection.FindOneAndDeleteAsync(
                Filter.Eq(token => token.TokenHash, tokenHash) & Filter.Gt(token => token.ExpiresAt, utcNow));
        }

        public async Task<PasswordResetToken?> FindValidAsync(string tokenHash, DateTime utcNow)
        {
            return await Collection.Find(
                Filter.Eq(token => token.TokenHash, tokenHash) & Filter.Gt(token => token.ExpiresAt, utcNow)).FirstOrDefaultAsync();
        }

        public async Task DeleteForUserAsync(string userId)
        {
            await Collection.DeleteManyAsync(Filter.Eq(token => token.UserId, userId));
        }
    }
}
