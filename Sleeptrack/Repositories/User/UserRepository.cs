using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux comptes.</summary>
    public class UserRepository : MongoRepository<User>, IUserRepository, IIndexedRepository
    {
        public UserRepository(MongoDbContext context) : base(context.Users)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateUniqueIndexAsync(Builders<User>.IndexKeys.Ascending(user => user.Email), "ux_users_email");
            await CreateIndexAsync(Builders<User>.IndexKeys.Ascending(user => user.Role).Ascending(user => user.Email),
                "ix_users_role_email");
        }

        public async Task<User?> FindByEmailAsync(string email)
        {
            var normalized = email.Trim().ToLowerInvariant();
            return await Collection.Find(Builders<User>.Filter.Eq(user => user.Email, normalized)).FirstOrDefaultAsync();
        }

        public async Task<Dictionary<string, string>> GetEmailsByIdsAsync(IReadOnlyCollection<string> ids)
        {
            var valid = ids.Where(id => ObjectId.TryParse(id, out _)).Distinct().ToList();
            if (valid.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            var users = await Collection.Find(Builders<User>.Filter.In(user => user.Id, valid)).ToListAsync();
            return users.Where(user => user.Id != null).ToDictionary(user => user.Id!, user => user.Email);
        }

        public async Task<bool> UpdatePasswordAsync(string id, string passwordHash, string securityStamp)
        {
            var result = await Collection.UpdateOneAsync(
                Builders<User>.Filter.Eq(user => user.Id, id),
                Builders<User>.Update.Set(user => user.PasswordHash, passwordHash).Set(user => user.SecurityStamp, securityStamp));
            return result.MatchedCount > 0;
        }

        public async Task<bool> UpdateLoginAttemptsAsync(string id, int failedLoginCount, DateTime? loginBlockedUntil)
        {
            var result = await Collection.UpdateOneAsync(
                Builders<User>.Filter.Eq(user => user.Id, id),
                Builders<User>.Update.Set(user => user.FailedLoginCount, failedLoginCount)
                    .Set(user => user.LoginBlockedUntil, loginBlockedUntil));
            return result.MatchedCount > 0;
        }

        public async Task<bool> UpdateTwoFactorAsync(string id, TwoFactorSettings settings)
        {
            var result = await Collection.UpdateOneAsync(
                Builders<User>.Filter.Eq(user => user.Id, id),
                Builders<User>.Update.Set(user => user.TwoFactor, settings));
            return result.MatchedCount > 0;
        }

        public async Task<bool> UpdateRoleAsync(string id, string role)
        {
            var result = await Collection.UpdateOneAsync(
                Builders<User>.Filter.Eq(user => user.Id, id),
                Builders<User>.Update.Set(user => user.Role, role));
            return result.MatchedCount > 0;
        }
    }
}
