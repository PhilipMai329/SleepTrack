using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Mongo;

/// <summary>Tests MongoDB du compte.</summary>
[Collection(MongoDbCollection.Name)]
[Trait("Category", "MongoDB")]
public class AccountRepositoryTests
{
    private readonly MongoDbFixture _mongo;

    public AccountRepositoryTests(MongoDbFixture mongo) => _mongo = mongo;

    [Fact]
    public async Task AResetTokenCanBeConsumedOnlyOnceEvenAtTheSameTime()
    {
        var repository = new PasswordResetTokenRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        await repository.AddAsync(Token(NewId(), "empreinte-1", DateTime.UtcNow.AddHours(2)));

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            repository.ConsumeAsync("empreinte-1", DateTime.UtcNow)));

        Assert.Single(results, token => token != null);
        Assert.Empty(await repository.GetAllAsync());
    }

    [Fact]
    public async Task AnExpiredResetTokenIsNotConsumed()
    {
        var repository = new PasswordResetTokenRepository(_mongo.NewContext());
        await repository.AddAsync(Token(NewId(), "empreinte-expiree", DateTime.UtcNow.AddMinutes(-1)));

        Assert.Null(await repository.ConsumeAsync("empreinte-expiree", DateTime.UtcNow));
        Assert.Null(await repository.ConsumeAsync("inconnue", DateTime.UtcNow));
    }

    [Fact]
    public async Task ResetTokensExpireThroughATtlIndexAndAreUnique()
    {
        var context = _mongo.NewContext();
        var repository = new PasswordResetTokenRepository(context);
        await repository.EnsureIndexesAsync();

        var indexes = await (await context.PasswordResetTokens.Indexes.ListAsync()).ToListAsync();
        var ttl = Assert.Single(indexes, index => index["name"] == "ttl_password_reset_tokens_expires");
        Assert.Equal(0, ttl["expireAfterSeconds"].ToInt32());

        await repository.AddAsync(Token(NewId(), "meme-empreinte", DateTime.UtcNow.AddHours(1)));
        await Assert.ThrowsAsync<DuplicateKeyException>(() =>
            repository.AddAsync(Token(NewId(), "meme-empreinte", DateTime.UtcNow.AddHours(1))));
    }

    [Fact]
    public async Task DeleteForUserRemovesOnlyThatUsersTokens()
    {
        var repository = new PasswordResetTokenRepository(_mongo.NewContext());
        var userId = NewId();
        await repository.AddAsync(Token(userId, "a", DateTime.UtcNow.AddHours(1)));
        await repository.AddAsync(Token(userId, "b", DateTime.UtcNow.AddHours(1)));
        await repository.AddAsync(Token(NewId(), "c", DateTime.UtcNow.AddHours(1)));

        await repository.DeleteForUserAsync(userId);

        Assert.Equal("c", Assert.Single(await repository.GetAllAsync()).TokenHash);
    }

    [Fact]
    public async Task UpdatePasswordReplacesTheHashAndTheSecurityStamp()
    {
        var users = new UserRepository(_mongo.NewContext());
        var user = new User { Email = "reset@exemple.test", PasswordHash = "ancien", SecurityStamp = "ancienne" };
        await users.AddAsync(user);

        Assert.True(await users.UpdatePasswordAsync(user.Id!, "nouveau", "nouvelle"));
        Assert.False(await users.UpdatePasswordAsync(NewId(), "x", "y"));

        var saved = (await users.GetByIdAsync(user.Id!))!;
        Assert.Equal("nouveau", saved.PasswordHash);
        Assert.Equal("nouvelle", saved.SecurityStamp);
    }

    [Fact]
    public async Task DeletingAnAccountRemovesAllItsDocumentsAndOnlyThose()
    {
        var context = _mongo.NewContext();
        var users = new UserRepository(context);
        var me = new User { Email = "moi@exemple.test" };
        var other = new User { Email = "autre@exemple.test" };
        await users.AddAsync(me);
        await users.AddAsync(other);

        foreach (var userId in new[] { me.Id!, other.Id! })
        {
            await new SleepEntryRepository(context).AddAsync(new SleepEntry { UserId = userId, Date = new DateOnly(2026, 1, 15) });
            await new HabitEntryRepository(context).AddAsync(new HabitEntry { UserId = userId, Date = new DateOnly(2026, 1, 15) });
            await new SleepScoreRepository(context).AddAsync(new SleepScore { UserId = userId, Date = new DateOnly(2026, 1, 15) });
            await new CreditTransactionRepository(context).AddAsync(userId, CreditTransactionType.FreeGrant, 10);
            await new OrderRepository(context).AddAsync(new Order { UserId = userId, StripeSessionId = "cs_test_" + userId });
            await new ReportRepository(context).AddAsync(new Report { UserId = userId });
            await new PasswordResetTokenRepository(context).AddAsync(Token(userId, "jeton-" + userId, DateTime.UtcNow.AddHours(1)));
        }

        var article = new Article { Title = "Article", Slug = "article", Body = "Texte", AuthorUserId = me.Id };
        await new ArticleRepository(context).AddAsync(article);

        var friendships = new FriendshipRepository(context);
        var third = ObjectId.GenerateNewId().ToString();
        await friendships.AddAsync(new Friendship
        {
            RequesterId = other.Id!, RecipientId = me.Id!, PairKey = Friendship.PairKeyFor(other.Id!, me.Id!)
        });
        var kept = new Friendship { RequesterId = other.Id!, RecipientId = third, PairKey = Friendship.PairKeyFor(other.Id!, third) };
        await friendships.AddAsync(kept);

        var accounts = new AccountRepository(context);
        Assert.True(await accounts.DeleteAsync(me.Id!));
        Assert.False(await accounts.DeleteAsync(me.Id!));

        Assert.Null(await accounts.FindByIdAsync(me.Id!));
        Assert.Equal(0L, await CountAsync(context.SleepEntries, Builders<SleepEntry>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.HabitEntries, Builders<HabitEntry>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.SleepScores, Builders<SleepScore>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.CreditTransactions, Builders<CreditTransaction>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.CreditBalances, Builders<CreditBalance>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.Orders, Builders<Order>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.Reports, Builders<Report>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.PasswordResetTokens, Builders<PasswordResetToken>.Filter.Eq(item => item.UserId, me.Id)));
        Assert.Equal(0L, await CountAsync(context.Friendships,
            Builders<Friendship>.Filter.Eq(item => item.RequesterId, me.Id) | Builders<Friendship>.Filter.Eq(item => item.RecipientId, me.Id)));
        Assert.NotNull(await friendships.GetByIdAsync(kept.Id!));

        Assert.Null((await new ArticleRepository(context).GetByIdAsync(article.Id!))!.AuthorUserId);
        Assert.NotNull(await accounts.FindByIdAsync(other.Id!));
        Assert.Equal(1L, await CountAsync(context.SleepEntries, Builders<SleepEntry>.Filter.Eq(item => item.UserId, other.Id)));
        Assert.Equal(1L, await CountAsync(context.CreditBalances, Builders<CreditBalance>.Filter.Eq(item => item.UserId, other.Id)));
        Assert.Equal(1L, await CountAsync(context.PasswordResetTokens, Builders<PasswordResetToken>.Filter.Eq(item => item.UserId, other.Id)));
    }

    private static Task<long> CountAsync<T>(IMongoCollection<T> collection, FilterDefinition<T> filter) =>
        collection.CountDocumentsAsync(filter);

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    private static PasswordResetToken Token(string userId, string hash, DateTime expiresAt) => new()
    {
        UserId = userId,
        TokenHash = hash,
        ExpiresAt = expiresAt
    };
}
