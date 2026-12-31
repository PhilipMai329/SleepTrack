using System.Reflection;
using MongoDB.Bson;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Repositories en mémoire pour les tests.</summary>
public sealed class InMemoryStore
{
    public object Gate { get; } = new();
    public List<User> Users { get; } = [];
    public List<SleepEntry> SleepEntries { get; } = [];
    public List<HabitEntry> HabitEntries { get; } = [];
    public List<SleepScore> SleepScores { get; } = [];
    public List<CreditTransaction> CreditTransactions { get; } = [];
    public List<Report> Reports { get; } = [];
    public List<Order> Orders { get; } = [];
    public List<Article> Articles { get; } = [];
    public List<Equipment> Equipment { get; } = [];
    public List<PasswordResetToken> PasswordResetTokens { get; } = [];
    public List<Friendship> Friendships { get; } = [];
    public List<Message> Messages { get; } = [];

    public bool FailNextPurchase { get; set; }
}

public abstract class InMemoryRepository<T> : IRepository<T> where T : class
{
    private static readonly PropertyInfo IdProperty =
        typeof(T).GetProperty("Id") ?? throw new InvalidOperationException($"{typeof(T).Name} n'a pas de propriété Id.");

    private readonly Func<InMemoryStore, List<T>> _items;

    protected InMemoryRepository(InMemoryStore store, Func<InMemoryStore, List<T>> items)
    {
        Store = store;
        _items = items;
    }

    protected InMemoryStore Store { get; }

    protected static string? IdOf(T item) => (string?)IdProperty.GetValue(item);

    protected virtual bool SameUniqueKey(T candidate, T existing) => false;

    private void EnsureUnique(List<T> items, T candidate, string? ignoredId)
    {
        if (items.Any(item => IdOf(item) != ignoredId && !ReferenceEquals(item, candidate) && SameUniqueKey(candidate, item)))
        {
            throw new DuplicateKeyException($"{typeof(T).Name} : un document avec la même clé unique existe déjà.");
        }
    }

    protected TResult Read<TResult>(Func<List<T>, TResult> query)
    {
        lock (Store.Gate)
        {
            return query(_items(Store));
        }
    }

    public Task<List<T>> GetAllAsync() => Task.FromResult(Read(items => items.ToList()));

    public Task<T?> GetByIdAsync(string id) =>
        Task.FromResult<T?>(Read(items => items.FirstOrDefault(item => IdOf(item) == id)));

    public Task AddAsync(T entity)
    {
        lock (Store.Gate)
        {
            EnsureUnique(_items(Store), entity, ignoredId: null);
            if (string.IsNullOrEmpty(IdOf(entity)))
            {
                IdProperty.SetValue(entity, ObjectId.GenerateNewId().ToString());
            }

            _items(Store).Add(entity);
        }

        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(string id, T entity)
    {
        lock (Store.Gate)
        {
            var items = _items(Store);
            var index = items.FindIndex(item => IdOf(item) == id);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            EnsureUnique(items, entity, ignoredId: id);
            items[index] = entity;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(string id) =>
        Task.FromResult(Read(items => items.RemoveAll(item => IdOf(item) == id) > 0));
}

public sealed class InMemoryUserRepository(InMemoryStore store)
    : InMemoryRepository<User>(store, s => s.Users), IUserRepository
{
    protected override bool SameUniqueKey(User candidate, User existing) => candidate.Email == existing.Email;

    public Task<User?> FindByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Task.FromResult<User?>(Read(users => users.FirstOrDefault(user => user.Email == normalized)));
    }

    public Task<Dictionary<string, string>> GetEmailsByIdsAsync(IReadOnlyCollection<string> ids) => Task.FromResult(Read(users =>
        users.Where(user => user.Id != null && ids.Contains(user.Id)).ToDictionary(user => user.Id!, user => user.Email)));

    public Task<bool> UpdatePasswordAsync(string id, string passwordHash, string securityStamp) => Task.FromResult(Read(users =>
    {
        var user = users.FirstOrDefault(item => item.Id == id);
        if (user == null)
        {
            return false;
        }

        user.PasswordHash = passwordHash;
        user.SecurityStamp = securityStamp;
        return true;
    }));

    public Task<bool> UpdateRoleAsync(string id, string role) => Task.FromResult(Read(users =>
    {
        var user = users.FirstOrDefault(item => item.Id == id);
        if (user == null)
        {
            return false;
        }

        user.Role = role;
        return true;
    }));

    public Task<bool> UpdateLoginAttemptsAsync(string id, int failedLoginCount, DateTime? loginBlockedUntil) => Task.FromResult(Read(users =>
    {
        var user = users.FirstOrDefault(item => item.Id == id);
        if (user == null)
        {
            return false;
        }

        user.FailedLoginCount = failedLoginCount;
        user.LoginBlockedUntil = loginBlockedUntil;
        return true;
    }));

    public Task<bool> UpdateTwoFactorAsync(string id, TwoFactorSettings settings) => Task.FromResult(Read(users =>
    {
        var user = users.FirstOrDefault(item => item.Id == id);
        if (user == null)
        {
            return false;
        }

        user.TwoFactor = settings;
        return true;
    }));
}

public sealed class InMemoryArticleRepository(InMemoryStore store)
    : InMemoryRepository<Article>(store, s => s.Articles), IArticleRepository
{
    protected override bool SameUniqueKey(Article candidate, Article existing) => candidate.Slug == existing.Slug;

    public Task<bool> SlugExistsAsync(string slug) => Task.FromResult(Read(items => items.Any(a => a.Slug == slug)));

    public Task<Article?> GetBySlugAsync(string slug) => Task.FromResult(Read(items => items.FirstOrDefault(a => a.Slug == slug)));

    public Task<PagedList<Article>> GetPageAsync(ArticleSearch search, PageRequest page) => Task.FromResult(Read(items =>
        items.Where(a => (search.Type == null || a.Type == search.Type)
                && a.Title.ContainsText(search.Title)
                && (string.IsNullOrWhiteSpace(search.Tag) || (a.Tags ?? "").Split(',', StringSplitOptions.TrimEntries)
                    .Any(tag => string.Equals(tag, search.Tag.Trim(), StringComparison.OrdinalIgnoreCase)))
                && (search.Visibility != ArticleVisibility.Published || a.PublishedAt <= search.UtcNow)
                && (search.Visibility != ArticleVisibility.Scheduled || a.PublishedAt > search.UtcNow))
            .OrderByDescending(a => a.PublishedAt)
            .ToPage(page)));
}

public sealed class InMemoryEquipmentRepository(InMemoryStore store)
    : InMemoryRepository<Equipment>(store, s => s.Equipment), IEquipmentRepository
{
    public Task<PagedList<Equipment>> GetPageAsync(string? name, PageRequest page) => Task.FromResult(Read(items =>
        items.Where(e => e.Name.ContainsText(name))
            .OrderBy(e => e.DisplayOrder).ThenBy(e => e.Name, StringComparer.Ordinal)
            .ToPage(page)));
}

public sealed class InMemorySleepEntryRepository(InMemoryStore store)
    : InMemoryRepository<SleepEntry>(store, s => s.SleepEntries), ISleepEntryRepository
{
    protected override bool SameUniqueKey(SleepEntry candidate, SleepEntry existing) =>
        candidate.UserId == existing.UserId && candidate.Date == existing.Date;

    public Task<List<SleepEntry>> GetByUserAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(e => e.UserId == userId).OrderByDescending(e => e.Date).ToList()));

    public Task<List<SleepEntry>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to) => Task.FromResult(Read(items =>
        items.Where(e => e.UserId == userId && e.Date >= from && e.Date <= to).OrderBy(e => e.Date).ToList()));

    public Task<PagedList<SleepEntry>> GetPageByUserAsync(string userId, DateOnly? from, DateOnly? to, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(e => e.UserId == userId && (from == null || e.Date >= from) && (to == null || e.Date <= to))
            .OrderByDescending(e => e.Date)
            .ToPage(page)));

    public Task<bool> ExistsForDateAsync(string userId, DateOnly date, string? excludeId = null) => Task.FromResult(Read(items =>
        items.Any(e => e.UserId == userId && e.Date == date && (excludeId == null || e.Id != excludeId))));
}

public sealed class InMemoryHabitEntryRepository(InMemoryStore store)
    : InMemoryRepository<HabitEntry>(store, s => s.HabitEntries), IHabitEntryRepository
{
    protected override bool SameUniqueKey(HabitEntry candidate, HabitEntry existing) =>
        candidate.UserId == existing.UserId && candidate.Date == existing.Date;

    public Task<List<HabitEntry>> GetByUserAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(e => e.UserId == userId).OrderByDescending(e => e.Date).ToList()));

    public Task<List<HabitEntry>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to) => Task.FromResult(Read(items =>
        items.Where(e => e.UserId == userId && e.Date >= from && e.Date <= to).OrderBy(e => e.Date).ToList()));

    public Task<HabitEntry?> GetByDateAsync(string userId, DateOnly date) => Task.FromResult<HabitEntry?>(Read(items =>
        items.FirstOrDefault(e => e.UserId == userId && e.Date == date)));

    public Task<PagedList<HabitEntry>> GetPageByUserAsync(string userId, DateOnly? from, DateOnly? to, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(e => e.UserId == userId && (from == null || e.Date >= from) && (to == null || e.Date <= to))
            .OrderByDescending(e => e.Date)
            .ToPage(page)));

    public Task<bool> ExistsForDateAsync(string userId, DateOnly date, string? excludeId = null) => Task.FromResult(Read(items =>
        items.Any(e => e.UserId == userId && e.Date == date && (excludeId == null || e.Id != excludeId))));
}

public sealed class InMemorySleepScoreRepository(InMemoryStore store)
    : InMemoryRepository<SleepScore>(store, s => s.SleepScores), ISleepScoreRepository
{
    protected override bool SameUniqueKey(SleepScore candidate, SleepScore existing) =>
        candidate.UserId == existing.UserId && candidate.Date == existing.Date;

    public Task<List<SleepScore>> GetByUserAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(s => s.UserId == userId).OrderByDescending(s => s.Date).ToList()));

    public Task<List<SleepScore>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to) => Task.FromResult(Read(items =>
        items.Where(s => s.UserId == userId && s.Date >= from && s.Date <= to).OrderBy(s => s.Date).ToList()));

    public Task<SleepScore?> GetByDateAsync(string userId, DateOnly date) => Task.FromResult<SleepScore?>(Read(items =>
        items.FirstOrDefault(s => s.UserId == userId && s.Date == date)));

    public Task<SleepScore?> GetLatestAsync(string userId) => Task.FromResult<SleepScore?>(Read(items =>
        items.Where(s => s.UserId == userId).OrderByDescending(s => s.Date).FirstOrDefault()));
}

public sealed class InMemoryCreditTransactionRepository(InMemoryStore store)
    : InMemoryRepository<CreditTransaction>(store, s => s.CreditTransactions), ICreditTransactionRepository
{
    public Task<int> GetBalanceAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(t => t.UserId == userId).Sum(t => t.Amount)));

    public Task<List<CreditTransaction>> GetByUserAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).ToList()));

    public Task<PagedList<CreditTransaction>> GetPageByUserAsync(string userId, CreditTransactionType? type, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(t => t.UserId == userId && (type == null || t.Type == type))
            .OrderByDescending(t => t.CreatedAt)
            .ToPage(page)));

    public Task<CreditTransaction?> AddAsync(string userId, CreditTransactionType type, int signedAmount,
        string? referenceId = null)
    {
        lock (Store.Gate)
        {
            if (type == CreditTransactionType.Purchase && Store.FailNextPurchase)
            {
                Store.FailNextPurchase = false;
                throw new InvalidOperationException("Panne simulée de la base pendant l'ajout des crédits.");
            }

            var mine = Store.CreditTransactions.Where(t => t.UserId == userId).ToList();
            if (type == CreditTransactionType.FreeGrant && mine.Any(t => t.Type == CreditTransactionType.FreeGrant))
            {
                return Task.FromResult<CreditTransaction?>(null);
            }

            if (referenceId != null && Store.CreditTransactions.Any(t => t.Type == type && t.ReferenceId == referenceId))
            {
                return Task.FromResult<CreditTransaction?>(null);
            }

            var balance = mine.Sum(t => t.Amount) + signedAmount;
            if (balance < 0)
            {
                return Task.FromResult<CreditTransaction?>(null);
            }

            var transaction = new CreditTransaction
            {
                Id = ObjectId.GenerateNewId().ToString(),
                UserId = userId,
                Type = type,
                Amount = signedAmount,
                Balance = balance,
                ReferenceId = referenceId,
                CreatedAt = DateTime.UtcNow
            };
            Store.CreditTransactions.Add(transaction);
            return Task.FromResult<CreditTransaction?>(transaction);
        }
    }
}

public sealed class InMemoryReportRepository(InMemoryStore store)
    : InMemoryRepository<Report>(store, s => s.Reports), IReportRepository
{
    public Task<bool> UpdateAiSummaryAsync(string id, string userId, string summary) => Task.FromResult(Read(items =>
    {
        var report = items.FirstOrDefault(r => r.Id == id && r.UserId == userId);
        if (report == null) return false;
        report.AiSummaryText = summary;
        report.PdfPath = "";
        return true;
    }));

    public Task<bool> UpdatePdfPathAsync(string id, string pdfPath) => Task.FromResult(Read(items =>
    {
        var report = items.FirstOrDefault(r => r.Id == id);
        if (report == null)
        {
            return false;
        }

        report.PdfPath = pdfPath;
        return true;
    }));

    public Task<List<Report>> GetByUserAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(r => r.UserId == userId).OrderByDescending(r => r.CreatedAt).ToList()));

    public Task<PagedList<Report>> GetPageByUserAsync(string userId, DateOnly? createdFrom, DateOnly? createdTo, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(r => r.UserId == userId && r.CreatedAt.InDays(createdFrom, createdTo))
            .OrderByDescending(r => r.CreatedAt)
            .ToPage(page)));
}

public sealed class InMemoryOrderRepository(InMemoryStore store)
    : InMemoryRepository<Order>(store, s => s.Orders), IOrderRepository
{
    protected override bool SameUniqueKey(Order candidate, Order existing) =>
        candidate.StripeSessionId == existing.StripeSessionId;

    public string NewId() => ObjectId.GenerateNewId().ToString();

    public Task<List<Order>> GetByUserAsync(string userId) => Task.FromResult(Read(items =>
        items.Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAt).ToList()));

    public Task<PagedList<Order>> GetPageByUserAsync(string userId, OrderStatus? status, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(o => o.UserId == userId && (status == null || o.Status == status))
            .OrderByDescending(o => o.CreatedAt)
            .ToPage(page)));

    public Task<Order?> GetByStripeSessionIdAsync(string stripeSessionId) => Task.FromResult<Order?>(Read(items =>
        items.FirstOrDefault(o => o.StripeSessionId == stripeSessionId)));

    public Task<bool> TryMarkPaidAsync(string id) => Task.FromResult(Read(items =>
    {
        var order = items.FirstOrDefault(o => o.Id == id && o.Status != OrderStatus.Paid);
        if (order == null)
        {
            return false;
        }

        order.Status = OrderStatus.Paid;
        return true;
    }));

    public Task<bool> TryMarkFailedAsync(string id) => Task.FromResult(Read(items =>
    {
        var order = items.FirstOrDefault(o => o.Id == id && o.Status == OrderStatus.Pending);
        if (order == null)
        {
            return false;
        }

        order.Status = OrderStatus.Failed;
        return true;
    }));
}

public sealed class InMemoryFriendshipRepository(InMemoryStore store)
    : InMemoryRepository<Friendship>(store, s => s.Friendships), IFriendshipRepository
{
    protected override bool SameUniqueKey(Friendship candidate, Friendship existing) => candidate.PairKey == existing.PairKey;

    public Task<PagedList<Friendship>> GetFriendsPageAsync(string userId, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == userId || f.RecipientId == userId))
            .OrderByDescending(f => f.AcceptedAt).ThenByDescending(f => f.Id, StringComparer.Ordinal)
            .ToPage(page)));

    public Task<PagedList<Friendship>> GetRequestsPageAsync(string userId, FriendRequestDirection direction, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(f => f.Status == FriendshipStatus.Pending
                && (direction == FriendRequestDirection.Received ? f.RecipientId == userId : f.RequesterId == userId))
            .OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id, StringComparer.Ordinal)
            .ToPage(page)));

    public Task<bool> AreFriendsAsync(string userId, string otherUserId) => Task.FromResult(Read(items =>
        userId != otherUserId && items.Any(f => f.PairKey == Friendship.PairKeyFor(userId, otherUserId)
            && f.Status == FriendshipStatus.Accepted)));

    public Task<bool> TryAcceptAsync(string id, string recipientId, DateTime acceptedAt) => Task.FromResult(Read(items =>
    {
        var friendship = items.FirstOrDefault(f => f.Id == id && f.RecipientId == recipientId && f.Status == FriendshipStatus.Pending);
        if (friendship == null)
        {
            return false;
        }

        friendship.Status = FriendshipStatus.Accepted;
        friendship.AcceptedAt = acceptedAt;
        return true;
    }));

    public Task<bool> DeleteReceivedRequestAsync(string id, string recipientId) => Task.FromResult(Read(items =>
        items.RemoveAll(f => f.Id == id && f.RecipientId == recipientId && f.Status == FriendshipStatus.Pending) > 0));

    public Task<bool> DeleteForParticipantAsync(string id, string userId) => Task.FromResult(Read(items =>
        items.RemoveAll(f => f.Id == id && (f.RequesterId == userId || f.RecipientId == userId)) > 0));
}

public sealed class InMemoryMessageRepository(InMemoryStore store)
    : InMemoryRepository<Message>(store, s => s.Messages), IMessageRepository
{
    public Task<PagedList<Message>> GetConversationPageAsync(string conversationKey, PageRequest page) =>
        Task.FromResult(Read(items => items
            .Where(m => m.ConversationKey == conversationKey)
            .OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id, StringComparer.Ordinal)
            .ToPage(page)));

    public Task<long> MarkConversationReadAsync(string recipientId, string conversationKey, DateTime readAt) =>
        Task.FromResult(Read(items =>
        {
            var unread = items.Where(m => m.ConversationKey == conversationKey && m.RecipientId == recipientId && m.ReadAt == null).ToList();
            unread.ForEach(m => m.ReadAt = readAt);
            return (long)unread.Count;
        }));

    public Task<long> CountUnreadAsync(string recipientId) =>
        Task.FromResult(Read(items => (long)items.Count(m => m.RecipientId == recipientId && m.ReadAt == null)));
}

public sealed class InMemoryAdminUserRepository(InMemoryStore store) : IAdminUserRepository
{
    public Task<PagedList<User>> GetUsersPageAsync(UserSearch search, PageRequest page) => Locked(() =>
        store.Users
            .Where(user => user.Email.ContainsText(search.Email)
                && (string.IsNullOrWhiteSpace(search.Role) || user.Role == search.Role)
                && (search.Locked == null || user.IsLockedOut(search.UtcNow) == search.Locked))
            .OrderBy(user => user.Email, StringComparer.Ordinal)
            .ToPage(page));

    public Task<Dictionary<string, int>> GetBalancesAsync(IReadOnlyCollection<string> userIds) => Locked(() =>
        store.CreditTransactions.Where(t => t.UserId != null && userIds.Contains(t.UserId))
            .GroupBy(t => t.UserId!).ToDictionary(group => group.Key, group => group.Sum(t => t.Amount)));

    public Task<Dictionary<string, int>> GetReportCountsAsync(IReadOnlyCollection<string> userIds) => Locked(() =>
        store.Reports.Where(r => r.UserId != null && userIds.Contains(r.UserId))
            .GroupBy(r => r.UserId!).ToDictionary(group => group.Key, group => group.Count()));

    public Task<Dictionary<string, string>> GetEmailsAsync(IReadOnlyCollection<string> userIds) => Locked(() =>
        store.Users.Where(user => user.Id != null && userIds.Contains(user.Id))
            .ToDictionary(user => user.Id!, user => user.Email));

    public Task<User?> FindByIdAsync(string userId) => Locked(() => store.Users.FirstOrDefault(user => user.Id == userId));

    public Task<bool> SetRoleAsync(string userId, string role) => Locked(() =>
    {
        var user = store.Users.FirstOrDefault(item => item.Id == userId);
        if (user != null) user.Role = role;
        return user != null;
    });

    public Task<bool> SetLockoutEndAsync(string userId, DateTime? lockoutEnd) => Locked(() =>
    {
        var user = store.Users.FirstOrDefault(item => item.Id == userId);
        if (user != null) user.LockoutEnd = lockoutEnd;
        return user != null;
    });

    public Task<PagedList<CreditTransaction>> GetTransactionsPageAsync(string? userId, CreditTransactionType? type,
        DateOnly? from, DateOnly? to, PageRequest page) => Locked(() =>
        store.CreditTransactions
            .Where(t => (string.IsNullOrEmpty(userId) || t.UserId == userId) && (type == null || t.Type == type)
                && t.CreatedAt.InDays(from, to))
            .OrderByDescending(t => t.CreatedAt)
            .ToPage(page));

    public Task<PagedList<Report>> GetReportsPageAsync(string? userId, DateOnly? from, DateOnly? to, PageRequest page) => Locked(() =>
        store.Reports
            .Where(r => (string.IsNullOrEmpty(userId) || r.UserId == userId) && r.CreatedAt.InDays(from, to))
            .OrderByDescending(r => r.CreatedAt)
            .ToPage(page));

    private Task<TResult> Locked<TResult>(Func<TResult> read)
    {
        lock (store.Gate)
        {
            return Task.FromResult(read());
        }
    }
}

public sealed class InMemoryUserDataRepository(InMemoryStore store) : IUserDataRepository
{
    public Task<UserDataExport?> GetExportDataAsync(string userId)
    {
        lock (store.Gate)
        {
            var user = store.Users.FirstOrDefault(item => item.Id == userId);
            if (user == null)
            {
                return Task.FromResult<UserDataExport?>(null);
            }

            return Task.FromResult<UserDataExport?>(new UserDataExport(
                new ExportedProfile(user.Email, user.DateOfBirth, user.TimeZone, user.TargetSleepHours, user.Goal, user.CreatedAt),
                store.SleepEntries.Where(e => e.UserId == userId).OrderBy(e => e.Date)
                    .Select(e => new ExportedSleepEntry(e.Id ?? "", e.Date, e.BedTime, e.WakeTime, e.SleepOnsetMinutes,
                        e.Awakenings, e.QualityRating, e.RefreshmentRating, e.Notes, e.DreamJournal, e.CreatedAt)).ToList(),
                store.HabitEntries.Where(e => e.UserId == userId).OrderBy(e => e.Date)
                    .Select(e => new ExportedHabitEntry(e.Id ?? "", e.Date, e.CaffeineLastTime, e.AlcoholDrinks,
                        e.ScreenMinutesBeforeBed, e.ExerciseMinutes, e.StressLevel, e.NapMinutes, e.Notes, e.CreatedAt)).ToList(),
                store.SleepScores.Where(s => s.UserId == userId).OrderBy(s => s.Date)
                    .Select(s => new ExportedSleepScore(s.Id ?? "", s.Date, s.DurationScore, s.QualityScore, s.RoutineScore,
                        s.TotalScore, s.ComponentsJson, s.HabitScore)).ToList(),
                store.CreditTransactions.Where(t => t.UserId == userId).OrderBy(t => t.CreatedAt)
                    .Select(t => new ExportedCreditTransaction(t.Id ?? "", t.Type, t.Amount, t.Balance, t.CreatedAt, t.ReferenceId)).ToList(),
                store.Orders.Where(o => o.UserId == userId).OrderBy(o => o.CreatedAt)
                    .Select(o => new ExportedOrder(o.Id ?? "", o.AmountUsd, o.Status, o.CreditsGranted, o.CreatedAt)).ToList(),
                store.Reports.Where(r => r.UserId == userId).OrderBy(r => r.CreatedAt)
                    .Select(r => new ExportedReport(r.Id ?? "", r.DateRangeStart, r.DateRangeEnd, r.ScoresJson,
                        r.RecommendationsJson, r.AiSummaryText, r.CreatedAt)).ToList(),
                store.Articles.Where(a => a.AuthorUserId == userId).OrderBy(a => a.PublishedAt)
                    .Select(a => new ExportedArticle(a.Id ?? "", a.Title, a.Slug, a.Type, a.Summary, a.Body,
                        a.CoverImageUrl, a.Tags, a.PublishedAt)).ToList(),
                store.Friendships.Where(f => f.RequesterId == userId || f.RecipientId == userId).OrderBy(f => f.CreatedAt)
                    .Select(f => new ExportedFriendship(f.Id ?? "",
                        store.Users.FirstOrDefault(u => u.Id == f.OtherUserId(userId))?.Email ?? "", f.Status,
                        f.RecipientId == userId ? FriendRequestDirection.Received : FriendRequestDirection.Sent,
                        f.CreatedAt, f.AcceptedAt)).ToList(),
                store.Messages.Where(m => m.SenderId == userId || m.RecipientId == userId).OrderBy(m => m.SentAt)
                    .Select(m => new ExportedMessage(m.Id ?? "",
                        store.Users.FirstOrDefault(u => u.Id == (m.SenderId == userId ? m.RecipientId : m.SenderId))?.Email ?? "",
                        m.SenderId == userId ? MessageDirection.Sent : MessageDirection.Received,
                        m.Text, m.SentAt, m.ReadAt)).ToList()));
        }
    }
}

public sealed class InMemoryPasswordResetTokenRepository(InMemoryStore store)
    : InMemoryRepository<PasswordResetToken>(store, s => s.PasswordResetTokens), IPasswordResetTokenRepository
{
    protected override bool SameUniqueKey(PasswordResetToken candidate, PasswordResetToken existing) =>
        candidate.TokenHash == existing.TokenHash;

    public Task<PasswordResetToken?> ConsumeAsync(string tokenHash, DateTime utcNow) => Task.FromResult(Read(items =>
    {
        var token = items.FirstOrDefault(item => item.TokenHash == tokenHash && item.ExpiresAt > utcNow);
        if (token != null)
        {
            items.Remove(token);
        }

        return token;
    }));

    public Task<PasswordResetToken?> FindValidAsync(string tokenHash, DateTime utcNow) => Task.FromResult(Read(items =>
        items.FirstOrDefault(item => item.TokenHash == tokenHash && item.ExpiresAt > utcNow)));

    public Task DeleteForUserAsync(string userId) =>
        Task.FromResult(Read(items => items.RemoveAll(item => item.UserId == userId)));
}

public sealed class InMemoryAccountRepository(InMemoryStore store) : IAccountRepository
{
    public Task<User?> FindByIdAsync(string userId)
    {
        lock (store.Gate)
        {
            return Task.FromResult(store.Users.FirstOrDefault(user => user.Id == userId));
        }
    }

    public Task<bool> DeleteAsync(string userId)
    {
        lock (store.Gate)
        {
            if (!store.Users.Any(user => user.Id == userId))
            {
                return Task.FromResult(false);
            }

            store.SleepEntries.RemoveAll(item => item.UserId == userId);
            store.HabitEntries.RemoveAll(item => item.UserId == userId);
            store.SleepScores.RemoveAll(item => item.UserId == userId);
            store.CreditTransactions.RemoveAll(item => item.UserId == userId);
            store.Orders.RemoveAll(item => item.UserId == userId);
            store.Reports.RemoveAll(item => item.UserId == userId);
            store.PasswordResetTokens.RemoveAll(item => item.UserId == userId);
            store.Friendships.RemoveAll(item => item.RequesterId == userId || item.RecipientId == userId);
            store.Messages.RemoveAll(item => item.SenderId == userId || item.RecipientId == userId);
            foreach (var article in store.Articles.Where(item => item.AuthorUserId == userId))
            {
                article.AuthorUserId = null;
            }

            store.Users.RemoveAll(user => user.Id == userId);
            return Task.FromResult(true);
        }
    }
}
