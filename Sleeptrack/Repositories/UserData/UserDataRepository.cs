using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Lecture des données à exporter.</summary>
    public class UserDataRepository : IUserDataRepository
    {
        private readonly MongoDbContext _context;

        public UserDataRepository(MongoDbContext context)
        {
            _context = context;
        }

        public async Task<UserDataExport?> GetExportDataAsync(string userId)
        {
            var user = await _context.Users.Find(Builders<User>.Filter.Eq(item => item.Id, userId)).FirstOrDefaultAsync();
            if (user == null)
            {
                return null;
            }

            var sleepEntries = await _context.SleepEntries
                .Find(Builders<SleepEntry>.Filter.Eq(entry => entry.UserId, userId))
                .SortBy(entry => entry.Date).ToListAsync();
            var habitEntries = await _context.HabitEntries
                .Find(Builders<HabitEntry>.Filter.Eq(entry => entry.UserId, userId))
                .SortBy(entry => entry.Date).ToListAsync();
            var sleepScores = await _context.SleepScores
                .Find(Builders<SleepScore>.Filter.Eq(score => score.UserId, userId))
                .SortBy(score => score.Date).ToListAsync();
            var transactions = await _context.CreditTransactions
                .Find(Builders<CreditTransaction>.Filter.Eq(transaction => transaction.UserId, userId))
                .SortBy(transaction => transaction.CreatedAt).ToListAsync();
            var orders = await _context.Orders
                .Find(Builders<Order>.Filter.Eq(order => order.UserId, userId))
                .SortBy(order => order.CreatedAt).ToListAsync();
            var reports = await _context.Reports
                .Find(Builders<Report>.Filter.Eq(report => report.UserId, userId))
                .SortBy(report => report.CreatedAt).ToListAsync();
            var articles = await _context.Articles
                .Find(Builders<Article>.Filter.Eq(article => article.AuthorUserId, userId))
                .SortBy(article => article.PublishedAt).ToListAsync();
            var friendships = await _context.Friendships
                .Find(Builders<Friendship>.Filter.Eq(friendship => friendship.RequesterId, userId)
                    | Builders<Friendship>.Filter.Eq(friendship => friendship.RecipientId, userId))
                .SortBy(friendship => friendship.CreatedAt).ToListAsync();
            var messages = await _context.Messages
                .Find(Builders<Message>.Filter.Eq(message => message.SenderId, userId)
                    | Builders<Message>.Filter.Eq(message => message.RecipientId, userId))
                .SortBy(message => message.SentAt).ToListAsync();
            var friendIds = friendships.Select(friendship => friendship.OtherUserId(userId))
                .Concat(messages.Select(message => message.SenderId == userId ? message.RecipientId : message.SenderId))
                .Distinct().ToList();
            var friendEmails = friendIds.Count == 0
                ? new Dictionary<string, string>()
                : (await _context.Users.Find(Builders<User>.Filter.In(item => item.Id, friendIds)).ToListAsync())
                    .ToDictionary(item => item.Id!, item => item.Email);

            return new UserDataExport(
                new ExportedProfile(user.Email, user.DateOfBirth, user.TimeZone, user.TargetSleepHours, user.Goal, user.CreatedAt),
                sleepEntries.Select(entry => new ExportedSleepEntry(entry.Id ?? "", entry.Date, entry.BedTime, entry.WakeTime,
                    entry.SleepOnsetMinutes, entry.Awakenings, entry.QualityRating, entry.RefreshmentRating,
                    entry.Notes, entry.DreamJournal, entry.CreatedAt)).ToList(),
                habitEntries.Select(entry => new ExportedHabitEntry(entry.Id ?? "", entry.Date, entry.CaffeineLastTime,
                    entry.AlcoholDrinks, entry.ScreenMinutesBeforeBed, entry.ExerciseMinutes, entry.StressLevel,
                    entry.NapMinutes, entry.Notes, entry.CreatedAt)).ToList(),
                sleepScores.Select(score => new ExportedSleepScore(score.Id ?? "", score.Date, score.DurationScore,
                    score.QualityScore, score.RoutineScore, score.TotalScore, score.ComponentsJson, score.HabitScore)).ToList(),
                transactions.Select(transaction => new ExportedCreditTransaction(transaction.Id ?? "", transaction.Type,
                    transaction.Amount, transaction.Balance, transaction.CreatedAt, transaction.ReferenceId)).ToList(),
                orders.Select(order => new ExportedOrder(order.Id ?? "", order.AmountUsd, order.Status,
                    order.CreditsGranted, order.CreatedAt)).ToList(),
                reports.Select(report => new ExportedReport(report.Id ?? "", report.DateRangeStart, report.DateRangeEnd,
                    report.ScoresJson, report.RecommendationsJson, report.AiSummaryText, report.CreatedAt)).ToList(),
                articles.Select(article => new ExportedArticle(article.Id ?? "", article.Title, article.Slug, article.Type,
                    article.Summary, article.Body, article.CoverImageUrl, article.Tags, article.PublishedAt)).ToList(),
                friendships.Select(friendship => new ExportedFriendship(friendship.Id ?? "",
                    friendEmails.GetValueOrDefault(friendship.OtherUserId(userId), ""), friendship.Status,
                    friendship.RecipientId == userId ? FriendRequestDirection.Received : FriendRequestDirection.Sent,
                    friendship.CreatedAt, friendship.AcceptedAt)).ToList(),
                messages.Select(message => new ExportedMessage(message.Id ?? "",
                    friendEmails.GetValueOrDefault(message.SenderId == userId ? message.RecipientId : message.SenderId, ""),
                    message.SenderId == userId ? MessageDirection.Sent : MessageDirection.Received,
                    message.Text, message.SentAt, message.ReadAt)).ToList());
        }
    }
}
