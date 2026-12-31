using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux scores.</summary>
    public class SleepScoreRepository : MongoRepository<SleepScore>, ISleepScoreRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<SleepScore> Filter = Builders<SleepScore>.Filter;

        public SleepScoreRepository(MongoDbContext context) : base(context.SleepScores)
        {
        }

        public Task EnsureIndexesAsync()
        {
            return CreateUniqueIndexAsync(
                Builders<SleepScore>.IndexKeys.Ascending(score => score.UserId).Ascending(score => score.Date),
                "ux_sleep_scores_user_date");
        }

        public async Task<List<SleepScore>> GetByUserAsync(string userId)
        {
            return await Collection.Find(Filter.Eq(score => score.UserId, userId))
                .SortByDescending(score => score.Date)
                .ToListAsync();
        }

        public async Task<List<SleepScore>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to)
        {
            var filter = Filter.Eq(score => score.UserId, userId)
                & Filter.Gte(score => score.Date, from)
                & Filter.Lte(score => score.Date, to);

            return await Collection.Find(filter).SortBy(score => score.Date).ToListAsync();
        }

        public async Task<SleepScore?> GetByDateAsync(string userId, DateOnly date)
        {
            var filter = Filter.Eq(score => score.UserId, userId) & Filter.Eq(score => score.Date, date);
            return await Collection.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<SleepScore?> GetLatestAsync(string userId)
        {
            return await Collection.Find(Filter.Eq(score => score.UserId, userId))
                .SortByDescending(score => score.Date)
                .FirstOrDefaultAsync();
        }
    }
}
