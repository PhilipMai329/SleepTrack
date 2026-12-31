using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Suppression complète d'un compte.</summary>
    public class AccountRepository : IAccountRepository
    {
        private readonly MongoDbContext _context;

        public AccountRepository(MongoDbContext context)
        {
            _context = context;
        }

        public async Task<User?> FindByIdAsync(string userId)
        {
            if (!ObjectId.TryParse(userId, out _))
            {
                return null;
            }

            return await _context.Users.Find(Builders<User>.Filter.Eq(user => user.Id, userId)).FirstOrDefaultAsync();
        }

        public async Task<bool> DeleteAsync(string userId)
        {
            if (await FindByIdAsync(userId) == null)
            {
                return false;
            }

            await _context.SleepEntries.DeleteManyAsync(Builders<SleepEntry>.Filter.Eq(entry => entry.UserId, userId));
            await _context.HabitEntries.DeleteManyAsync(Builders<HabitEntry>.Filter.Eq(entry => entry.UserId, userId));
            await _context.SleepScores.DeleteManyAsync(Builders<SleepScore>.Filter.Eq(score => score.UserId, userId));
            await _context.CreditTransactions.DeleteManyAsync(
                Builders<CreditTransaction>.Filter.Eq(transaction => transaction.UserId, userId));
            await _context.CreditBalances.DeleteManyAsync(Builders<CreditBalance>.Filter.Eq(balance => balance.UserId, userId));
            await _context.Orders.DeleteManyAsync(Builders<Order>.Filter.Eq(order => order.UserId, userId));
            await _context.Reports.DeleteManyAsync(Builders<Report>.Filter.Eq(report => report.UserId, userId));
            await _context.PasswordResetTokens.DeleteManyAsync(
                Builders<PasswordResetToken>.Filter.Eq(token => token.UserId, userId));
            await _context.Friendships.DeleteManyAsync(
                Builders<Friendship>.Filter.Eq(friendship => friendship.RequesterId, userId)
                | Builders<Friendship>.Filter.Eq(friendship => friendship.RecipientId, userId));
            await _context.Messages.DeleteManyAsync(
                Builders<Message>.Filter.Eq(message => message.SenderId, userId)
                | Builders<Message>.Filter.Eq(message => message.RecipientId, userId));

            await _context.Articles.UpdateManyAsync(
                Builders<Article>.Filter.Eq(article => article.AuthorUserId, userId),
                Builders<Article>.Update.Set(article => article.AuthorUserId, null));

            var result = await _context.Users.DeleteOneAsync(Builders<User>.Filter.Eq(user => user.Id, userId));
            return result.DeletedCount > 0;
        }
    }
}
