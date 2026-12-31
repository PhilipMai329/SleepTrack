using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Requêtes de l'administration.</summary>
    public class AdminUserRepository : IAdminUserRepository
    {
        private readonly IMongoCollection<User> _users;
        private readonly IMongoCollection<CreditTransaction> _transactions;
        private readonly IMongoCollection<Report> _reports;

        public AdminUserRepository(MongoDbContext context)
        {
            _users = context.Users;
            _transactions = context.CreditTransactions;
            _reports = context.Reports;
        }

        public Task<PagedList<User>> GetUsersPageAsync(UserSearch search, PageRequest page)
        {
            var filter = Builders<User>.Filter.Empty;
            if (!string.IsNullOrWhiteSpace(search.Email))
            {
                filter &= Builders<User>.Filter.Regex(user => user.Email, MongoPaging.Contains(search.Email));
            }
            if (!string.IsNullOrWhiteSpace(search.Role))
            {
                filter &= Builders<User>.Filter.Eq(user => user.Role, search.Role);
            }
            if (search.Locked == true)
            {
                filter &= Builders<User>.Filter.Gt(user => user.LockoutEnd, search.UtcNow);
            }
            else if (search.Locked == false)
            {
                filter &= Builders<User>.Filter.Eq(user => user.LockoutEnd, null)
                    | Builders<User>.Filter.Lte(user => user.LockoutEnd, search.UtcNow);
            }

            return _users.FindPageAsync(filter, Builders<User>.Sort.Ascending(user => user.Email), page);
        }

        public async Task<Dictionary<string, int>> GetBalancesAsync(IReadOnlyCollection<string> userIds)
        {
            var totals = await _transactions.Aggregate()
                .Match(Builders<CreditTransaction>.Filter.In(transaction => transaction.UserId, userIds))
                .Group(transaction => transaction.UserId, group => new { UserId = group.Key, Total = group.Sum(item => item.Amount) })
                .ToListAsync();
            return totals.Where(item => item.UserId != null).ToDictionary(item => item.UserId!, item => item.Total);
        }

        public async Task<Dictionary<string, int>> GetReportCountsAsync(IReadOnlyCollection<string> userIds)
        {
            var counts = await _reports.Aggregate()
                .Match(Builders<Report>.Filter.In(report => report.UserId, userIds))
                .Group(report => report.UserId, group => new { UserId = group.Key, Count = group.Count() })
                .ToListAsync();
            return counts.Where(item => item.UserId != null).ToDictionary(item => item.UserId!, item => item.Count);
        }

        public async Task<Dictionary<string, string>> GetEmailsAsync(IReadOnlyCollection<string> userIds)
        {
            var users = await _users.Find(Builders<User>.Filter.In(user => user.Id, userIds))
                .Project(user => new User { Id = user.Id, Email = user.Email })
                .ToListAsync();
            return users.Where(user => user.Id != null).ToDictionary(user => user.Id!, user => user.Email);
        }

        public async Task<User?> FindByIdAsync(string userId)
        {
            if (!ObjectId.TryParse(userId, out _))
            {
                return null;
            }

            return await _users.Find(Builders<User>.Filter.Eq(user => user.Id, userId)).FirstOrDefaultAsync();
        }

        public async Task<bool> SetRoleAsync(string userId, string role)
        {
            if (!ObjectId.TryParse(userId, out _))
            {
                return false;
            }

            var result = await _users.UpdateOneAsync(Builders<User>.Filter.Eq(user => user.Id, userId),
                Builders<User>.Update.Set(user => user.Role, role));
            return result.MatchedCount > 0;
        }

        public async Task<bool> SetLockoutEndAsync(string userId, DateTime? lockoutEnd)
        {
            if (!ObjectId.TryParse(userId, out _))
            {
                return false;
            }

            var result = await _users.UpdateOneAsync(Builders<User>.Filter.Eq(user => user.Id, userId),
                Builders<User>.Update.Set(user => user.LockoutEnd, lockoutEnd));
            return result.MatchedCount > 0;
        }

        public Task<PagedList<CreditTransaction>> GetTransactionsPageAsync(string? userId, CreditTransactionType? type,
            DateOnly? from, DateOnly? to, PageRequest page)
        {
            return _transactions.FindPageAsync(CreditTransactionFilters.Build(userId, type, from, to),
                CreditTransactionFilters.NewestFirst, page);
        }

        public async Task<PagedList<Report>> GetReportsPageAsync(string? userId, DateOnly? from, DateOnly? to, PageRequest page)
        {
            var filter = ReportFilters.Build(userId, from, to);
            var totalCount = await _reports.CountDocumentsAsync(filter);

            var items = await _reports.Find(filter)
                .SortByDescending(report => report.CreatedAt)
                .Skip(page.Skip)
                .Limit(page.PageSize)
                .Project(report => new Report
                {
                    Id = report.Id,
                    UserId = report.UserId,
                    DateRangeStart = report.DateRangeStart,
                    DateRangeEnd = report.DateRangeEnd,
                    PdfPath = report.PdfPath,
                    CreatedAt = report.CreatedAt
                })
                .ToListAsync();

            return new PagedList<Report>(items, totalCount);
        }
    }
}
