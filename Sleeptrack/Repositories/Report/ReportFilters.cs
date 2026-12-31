using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Filtres des rapports.</summary>
    internal static class ReportFilters
    {
        private static readonly FilterDefinitionBuilder<Report> Filter = Builders<Report>.Filter;

        public static FilterDefinition<Report> Build(string? userId, DateOnly? createdFrom, DateOnly? createdTo)
        {
            var filter = Filter.Empty;
            if (!string.IsNullOrEmpty(userId))
            {
                filter &= ObjectId.TryParse(userId, out _)
                    ? Filter.Eq(report => report.UserId, userId)
                    : Filter.In("_id", Array.Empty<ObjectId>());
            }
            if (createdFrom != null)
            {
                filter &= Filter.Gte(report => report.CreatedAt, UtcDay.Start(createdFrom.Value));
            }
            if (createdTo != null)
            {
                filter &= Filter.Lt(report => report.CreatedAt, UtcDay.EndExclusive(createdTo.Value));
            }

            return filter;
        }
    }
}
