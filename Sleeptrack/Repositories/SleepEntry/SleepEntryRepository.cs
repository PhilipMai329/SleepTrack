using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux nuits.</summary>
    public class SleepEntryRepository : MongoRepository<SleepEntry>, ISleepEntryRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<SleepEntry> Filter = Builders<SleepEntry>.Filter;

        public SleepEntryRepository(MongoDbContext context) : base(context.SleepEntries)
        {
        }

        public Task EnsureIndexesAsync()
        {
            return CreateUniqueIndexAsync(
                Builders<SleepEntry>.IndexKeys.Ascending(entry => entry.UserId).Ascending(entry => entry.Date),
                "ux_sleep_entries_user_date");
        }

        public async Task<List<SleepEntry>> GetByUserAsync(string userId)
        {
            return await Collection.Find(Filter.Eq(entry => entry.UserId, userId))
                .SortByDescending(entry => entry.Date)
                .ToListAsync();
        }

        public Task<PagedList<SleepEntry>> GetPageByUserAsync(string userId, DateOnly? from, DateOnly? to, PageRequest page)
        {
            var filter = Filter.Eq(entry => entry.UserId, userId);
            if (from != null)
            {
                filter &= Filter.Gte(entry => entry.Date, from.Value);
            }
            if (to != null)
            {
                filter &= Filter.Lte(entry => entry.Date, to.Value);
            }

            return FindPageAsync(filter, Builders<SleepEntry>.Sort.Descending(entry => entry.Date), page);
        }

        public async Task<List<SleepEntry>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to)
        {
            var filter = Filter.Eq(entry => entry.UserId, userId)
                & Filter.Gte(entry => entry.Date, from)
                & Filter.Lte(entry => entry.Date, to);

            return await Collection.Find(filter).SortBy(entry => entry.Date).ToListAsync();
        }

        public async Task<bool> ExistsForDateAsync(string userId, DateOnly date, string? excludeId = null)
        {
            var filter = Filter.Eq(entry => entry.UserId, userId) & Filter.Eq(entry => entry.Date, date);
            if (excludeId != null)
            {
                filter &= Filter.Ne(entry => entry.Id, excludeId);
            }

            return await Collection.Find(filter).AnyAsync();
        }
    }
}
