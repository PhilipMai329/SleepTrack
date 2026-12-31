using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Sleeptrack.Repositories
{
    /// <summary>Pagination MongoDB.</summary>
    public static class MongoPaging
    {
        public static async Task<PagedList<T>> FindPageAsync<T>(this IMongoCollection<T> collection,
            FilterDefinition<T> filter, SortDefinition<T> sort, PageRequest page)
        {
            var totalCount = await collection.CountDocumentsAsync(filter);
            var items = await collection.Find(filter)
                .Sort(sort)
                .Skip(page.Skip)
                .Limit(page.PageSize)
                .ToListAsync();

            return new PagedList<T>(items, totalCount);
        }

        public static BsonRegularExpression Contains(string text) => new(Regex.Escape(text.Trim()), "i");

        public static BsonRegularExpression ListItem(string item) => new($"(^|,)\\s*{Regex.Escape(item.Trim())}\\s*(,|$)", "i");
    }
}
