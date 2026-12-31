using Sleeptrack.Data;
using Sleeptrack.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux rapports.</summary>
    public class ReportRepository : MongoRepository<Report>, IReportRepository, IIndexedRepository
    {
        public ReportRepository(MongoDbContext context) : base(context.Reports)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateIndexAsync(Builders<Report>.IndexKeys.Ascending(report => report.UserId).Descending(report => report.CreatedAt),
                "ix_reports_user_created");
            await CreateIndexAsync(Builders<Report>.IndexKeys.Descending(report => report.CreatedAt), "ix_reports_created");
        }

        public async Task<bool> UpdatePdfPathAsync(string id, string pdfPath)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return false;
            }

            var result = await Collection.UpdateOneAsync(
                report => report.Id == id,
                Builders<Report>.Update.Set(report => report.PdfPath, pdfPath));

            return result.MatchedCount > 0;
        }

        public async Task<bool> UpdateAiSummaryAsync(string id, string userId, string summary)
        {
            if (!ObjectId.TryParse(id, out _) || !ObjectId.TryParse(userId, out _)) return false;

            var result = await Collection.UpdateOneAsync(
                report => report.Id == id && report.UserId == userId,
                Builders<Report>.Update.Set(report => report.AiSummaryText, summary)
                    .Set(report => report.PdfPath, ""));
            return result.MatchedCount > 0;
        }

        public async Task<List<Report>> GetByUserAsync(string userId)
        {
            return await Collection.Find(Builders<Report>.Filter.Eq(report => report.UserId, userId))
                .SortByDescending(report => report.CreatedAt)
                .ToListAsync();
        }

        public Task<PagedList<Report>> GetPageByUserAsync(string userId, DateOnly? createdFrom, DateOnly? createdTo, PageRequest page)
        {
            var filter = ReportFilters.Build(userId, createdFrom, createdTo);
            return FindPageAsync(filter, Builders<Report>.Sort.Descending(report => report.CreatedAt), page);
        }
    }
}
