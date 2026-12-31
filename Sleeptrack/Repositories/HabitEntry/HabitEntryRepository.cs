using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux habitudes.</summary>
    public class HabitEntryRepository : MongoRepository<HabitEntry>, IHabitEntryRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<HabitEntry> Filter = Builders<HabitEntry>.Filter;

        public HabitEntryRepository(MongoDbContext context) : base(context.HabitEntries)
        {
        }

        public Task EnsureIndexesAsync()
        {
            return CreateUniqueIndexAsync(
                Builders<HabitEntry>.IndexKeys.Ascending(entry => entry.UserId).Ascending(entry => entry.Date),
                "ux_habit_entries_user_date");
        }

        public async Task<List<HabitEntry>> GetByUserAsync(string userId)
        {
            return await Collection.Find(Filter.Eq(entry => entry.UserId, userId))
                .SortByDescending(entry => entry.Date)
                .ToListAsync();
        }

        public Task<PagedList<HabitEntry>> GetPageByUserAsync(string userId, DateOnly? from, DateOnly? to, PageRequest page)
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

            return FindPageAsync(filter, Builders<HabitEntry>.Sort.Descending(entry => entry.Date), page);
        }

        public async Task<List<HabitEntry>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to)
        {
            var filter = Filter.Eq(entry => entry.UserId, userId)
                & Filter.Gte(entry => entry.Date, from)
                & Filter.Lte(entry => entry.Date, to);

            return await Collection.Find(filter).SortBy(entry => entry.Date).ToListAsync();
        }

        public async Task<HabitEntry?> GetByDateAsync(string userId, DateOnly date)
        {
            var filter = Filter.Eq(entry => entry.UserId, userId) & Filter.Eq(entry => entry.Date, date);
            return await Collection.Find(filter).FirstOrDefaultAsync();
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
