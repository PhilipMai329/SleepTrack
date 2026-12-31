using MongoDB.Bson;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Mongo;

/// <summary>Tests MongoDB des repositories.</summary>
[Collection(MongoDbCollection.Name)]
[Trait("Category", "MongoDB")]
public class MongoRepositoryTests
{
    private static readonly DateOnly Night = new(2026, 1, 15);

    private readonly MongoDbFixture _mongo;

    public MongoRepositoryTests(MongoDbFixture mongo) => _mongo = mongo;

    [Fact]
    public async Task OnlyOneNightPerUserAndDate()
    {
        var repository = new SleepEntryRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var userId = NewId();

        await repository.AddAsync(SleepEntryFor(userId, Night));

        await Assert.ThrowsAsync<DuplicateKeyException>(() => repository.AddAsync(SleepEntryFor(userId, Night)));
        await repository.AddAsync(SleepEntryFor(userId, Night.AddDays(1)));
        await repository.AddAsync(SleepEntryFor(NewId(), Night));

        var moved = SleepEntryFor(userId, Night.AddDays(2));
        await repository.AddAsync(moved);
        moved.Date = Night;
        await Assert.ThrowsAsync<DuplicateKeyException>(() => repository.UpdateAsync(moved.Id!, moved));
        Assert.Equal(3, (await repository.GetByUserAsync(userId)).Count);
    }

    [Fact]
    public async Task OnlyOneHabitEntryPerUserAndDate()
    {
        var repository = new HabitEntryRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var userId = NewId();

        await repository.AddAsync(new HabitEntry { UserId = userId, Date = Night });

        await Assert.ThrowsAsync<DuplicateKeyException>(() =>
            repository.AddAsync(new HabitEntry { UserId = userId, Date = Night }));
        Assert.True(await repository.ExistsForDateAsync(userId, Night));
    }

    [Fact]
    public async Task SimultaneousInsertsOfTheSameNightKeepOnlyOne()
    {
        var repository = new SleepEntryRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var userId = NewId();

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            try
            {
                await repository.AddAsync(SleepEntryFor(userId, Night));
                return true;
            }
            catch (DuplicateKeyException)
            {
                return false;
            }
        }));

        Assert.Single(results, inserted => inserted);
        Assert.Single(await repository.GetByUserAsync(userId));
    }

    [Fact]
    public async Task OnlyOneAccountPerEmail()
    {
        var repository = new UserRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();

        await repository.AddAsync(new User { Email = "marie@exemple.test" });

        await Assert.ThrowsAsync<DuplicateKeyException>(() => repository.AddAsync(new User { Email = "marie@exemple.test" }));
        Assert.NotNull(await repository.FindByEmailAsync("MARIE@exemple.test"));
    }

    [Fact]
    public async Task AnIndexCannotBeCreatedOverExistingDuplicates()
    {
        var repository = new SleepEntryRepository(_mongo.NewContext());
        var userId = NewId();
        await repository.AddAsync(SleepEntryFor(userId, Night));
        await repository.AddAsync(SleepEntryFor(userId, Night));

        await Assert.ThrowsAsync<DuplicateKeyException>(repository.EnsureIndexesAsync);
    }

    [Fact]
    public async Task TryMarkPaidSucceedsOnceEvenWhenCalledAtTheSameTime()
    {
        var repository = new OrderRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var order = new Order
        {
            Id = repository.NewId(),
            UserId = NewId(),
            StripeSessionId = "cs_test_" + Guid.NewGuid().ToString("N"),
            AmountUsd = 10m,
            CreditsGranted = 30,
            Status = OrderStatus.Pending
        };
        await repository.AddAsync(order);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => repository.TryMarkPaidAsync(order.Id!)));

        Assert.Single(results, changed => changed);
        var saved = await repository.GetByStripeSessionIdAsync(order.StripeSessionId);
        Assert.Equal(OrderStatus.Paid, saved!.Status);
        Assert.Equal(10m, saved.AmountUsd);
        Assert.False(await repository.TryMarkPaidAsync(order.Id!));
        Assert.False(await repository.TryMarkFailedAsync(order.Id!));
    }

    [Fact]
    public async Task OnlyAPendingOrderCanFail()
    {
        var repository = new OrderRepository(_mongo.NewContext());
        var order = new Order { Id = repository.NewId(), UserId = NewId(), StripeSessionId = "cs_test_fail", Status = OrderStatus.Pending };
        await repository.AddAsync(order);

        Assert.True(await repository.TryMarkFailedAsync(order.Id!));
        Assert.False(await repository.TryMarkFailedAsync(order.Id!));
        Assert.Equal(OrderStatus.Failed, (await repository.GetByIdAsync(order.Id!))!.Status);
    }

    [Fact]
    public async Task OnlyOneOrderPerStripeSession()
    {
        var repository = new OrderRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();

        await repository.AddAsync(new Order { UserId = NewId(), StripeSessionId = "cs_test_same" });

        await Assert.ThrowsAsync<DuplicateKeyException>(() =>
            repository.AddAsync(new Order { UserId = NewId(), StripeSessionId = "cs_test_same" }));
    }

    [Fact]
    public async Task SimultaneousSpendsNeverMakeTheBalanceNegative()
    {
        var repository = new CreditTransactionRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var userId = NewId();
        Assert.NotNull(await repository.AddAsync(userId, CreditTransactionType.FreeGrant, 10));

        var results = await Task.WhenAll(Enumerable.Range(0, 25).Select(_ =>
            repository.AddAsync(userId, CreditTransactionType.Spend, -1)));

        Assert.Equal(10, results.Count(transaction => transaction != null));
        Assert.Equal(0, await repository.GetBalanceAsync(userId));
        Assert.Equal(11, (await repository.GetByUserAsync(userId)).Count);
        Assert.Null(await repository.AddAsync(userId, CreditTransactionType.Spend, -1));
    }

    [Fact]
    public async Task WelcomeCreditsAreGrantedOnce()
    {
        var repository = new CreditTransactionRepository(_mongo.NewContext());
        var userId = NewId();

        Assert.NotNull(await repository.AddAsync(userId, CreditTransactionType.FreeGrant, 10));
        Assert.Null(await repository.AddAsync(userId, CreditTransactionType.FreeGrant, 10));
        Assert.Equal(10, await repository.GetBalanceAsync(userId));
    }

    [Fact]
    public async Task AnOrderIsCreditedOnceEvenWhenTheWebhookArrivesTwiceAtTheSameTime()
    {
        var repository = new CreditTransactionRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var userId = NewId();
        var orderId = NewId();

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            repository.AddAsync(userId, CreditTransactionType.Purchase, 30, orderId)));

        Assert.Single(results, transaction => transaction != null);
        Assert.Equal(30, await repository.GetBalanceAsync(userId));
        Assert.Single(await repository.GetByUserAsync(userId));
    }

    [Fact]
    public async Task TheAdministratorRepositoryChangesRoleAndLockout()
    {
        var context = _mongo.NewContext();
        var users = new UserRepository(context);
        var admin = new AdminUserRepository(context);
        var user = new User { Email = "b@exemple.test" };
        await users.AddAsync(user);
        await users.AddAsync(new User { Email = "a@exemple.test" });
        var reports = new ReportRepository(context);
        await reports.AddAsync(new Report { UserId = user.Id, ScoresJson = "{\"nights\":1}", PdfPath = "x.pdf" });

        Assert.True(await admin.SetRoleAsync(user.Id!, Roles.Administrateur));
        Assert.True(await admin.SetLockoutEndAsync(user.Id!, DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)));
        Assert.False(await admin.SetRoleAsync(NewId(), Roles.Administrateur));

        var saved = (await admin.FindByIdAsync(user.Id!))!;
        Assert.Equal(Roles.Administrateur, saved.Role);
        Assert.True(saved.IsLockedOut(DateTime.UtcNow));
        var page = new PageRequest(1, 20);
        Assert.Equal(new[] { "a@exemple.test", "b@exemple.test" },
            (await admin.GetUsersPageAsync(new UserSearch(null, null, null, DateTime.UtcNow), page)).Items.Select(item => item.Email));

        var listed = Assert.Single((await admin.GetReportsPageAsync(null, null, null, page)).Items);
        Assert.Equal("", listed.ScoresJson);
        Assert.Equal("x.pdf", listed.PdfPath);

        Assert.True(await admin.SetLockoutEndAsync(user.Id!, null));
        Assert.False((await admin.FindByIdAsync(user.Id!))!.IsLockedOut(DateTime.UtcNow));
    }

    [Fact]
    public async Task TheExportContainsOnlyTheUsersDocuments()
    {
        var context = _mongo.NewContext();
        var users = new UserRepository(context);
        var me = new User { Email = "moi@exemple.test", TimeZone = "America/Toronto", TargetSleepHours = 8m };
        var other = new User { Email = "autre@exemple.test" };
        await users.AddAsync(me);
        await users.AddAsync(other);
        await new SleepEntryRepository(context).AddAsync(SleepEntryFor(me.Id!, Night));
        await new SleepEntryRepository(context).AddAsync(SleepEntryFor(other.Id!, Night));
        await new CreditTransactionRepository(context).AddAsync(me.Id!, CreditTransactionType.FreeGrant, 10);
        await new OrderRepository(context).AddAsync(new Order { UserId = me.Id, StripeSessionId = "cs_test_export", AmountUsd = 10m });

        var export = await new UserDataRepository(context).GetExportDataAsync(me.Id!);

        Assert.NotNull(export);
        Assert.Equal("moi@exemple.test", export.Profile.Email);
        Assert.Equal(Night, Assert.Single(export.SleepEntries).Date);
        Assert.Single(export.CreditTransactions);
        Assert.Equal(10m, Assert.Single(export.Orders).AmountUsd);
        Assert.Empty(export.Reports);
        Assert.Null(await new UserDataRepository(context).GetExportDataAsync(NewId()));
    }

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    private static SleepEntry SleepEntryFor(string userId, DateOnly date) => new()
    {
        UserId = userId,
        Date = date,
        BedTime = date.AddDays(-1).ToDateTime(new TimeOnly(22, 0)),
        WakeTime = date.ToDateTime(new TimeOnly(6, 0)),
        QualityRating = 8,
        RefreshmentRating = 8
    };
}
