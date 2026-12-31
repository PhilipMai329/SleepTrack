using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Mongo;

/// <summary>Tests MongoDB de la pagination.</summary>
[Collection(MongoDbCollection.Name)]
[Trait("Category", "MongoDB")]
public class MongoPaginationTests
{
    private static readonly DateOnly Day = new(2026, 3, 1);

    private readonly MongoDbFixture _mongo;

    public MongoPaginationTests(MongoDbFixture mongo) => _mongo = mongo;

    [Fact]
    public async Task NightsArePagedNewestFirstAndFilteredByDate()
    {
        var repository = new SleepEntryRepository(_mongo.NewContext());
        var userId = NewId();
        for (var i = 0; i < 25; i++)
        {
            await repository.AddAsync(Night(userId, Day.AddDays(i)));
        }
        await repository.AddAsync(Night(NewId(), Day));

        var second = await repository.GetPageByUserAsync(userId, null, null, new PageRequest(2, 10));
        Assert.Equal(25, second.TotalCount);
        Assert.Equal(Enumerable.Range(0, 10).Select(i => Day.AddDays(14 - i)), second.Items.Select(entry => entry.Date));

        var last = await repository.GetPageByUserAsync(userId, null, null, new PageRequest(3, 10));
        Assert.Equal(5, last.Items.Count);

        var range = await repository.GetPageByUserAsync(userId, Day.AddDays(3), Day.AddDays(5), new PageRequest(1, 20));
        Assert.Equal(3, range.TotalCount);
        Assert.Equal(new[] { Day.AddDays(5), Day.AddDays(4), Day.AddDays(3) }, range.Items.Select(entry => entry.Date));
    }

    [Fact]
    public async Task ArticlesAreFilteredByTypeTitleAndPublication()
    {
        var repository = new ArticleRepository(_mongo.NewContext());
        var now = DateTime.UtcNow;
        await repository.AddAsync(Article("Dormir 8 h (vraiment)", ArticleType.Conseil, now.AddDays(-2)));
        await repository.AddAsync(Article("Le café et le sommeil", ArticleType.Blog, now.AddDays(-1)));
        await repository.AddAsync(Article("CAFÉ programmé", ArticleType.Blog, now.AddDays(3)));

        var published = await repository.GetPageAsync(new ArticleSearch(null, null, ArticleVisibility.Published, now), new PageRequest(1, 20));
        Assert.Equal(new[] { "Le café et le sommeil", "Dormir 8 h (vraiment)" }, published.Items.Select(a => a.Title));

        var scheduled = await repository.GetPageAsync(new ArticleSearch(null, null, ArticleVisibility.Scheduled, now), new PageRequest(1, 20));
        Assert.Equal("CAFÉ programmé", Assert.Single(scheduled.Items).Title);

        var coffee = await repository.GetPageAsync(new ArticleSearch(null, "café", null, now), new PageRequest(1, 20));
        Assert.Equal(2, coffee.TotalCount);
        var parenthesis = await repository.GetPageAsync(new ArticleSearch(null, "(vraiment)", null, now), new PageRequest(1, 20));
        Assert.Equal("Dormir 8 h (vraiment)", Assert.Single(parenthesis.Items).Title);

        var tips = await repository.GetPageAsync(new ArticleSearch(ArticleType.Conseil, null, null, now), new PageRequest(1, 20));
        Assert.Equal(ArticleType.Conseil, Assert.Single(tips.Items).Type);

        var routine = await repository.GetPageAsync(new ArticleSearch(null, null, null, now, "ROUTINE"), new PageRequest(1, 20));
        Assert.Equal("Dormir 8 h (vraiment)", Assert.Single(routine.Items).Title);
        Assert.Empty((await repository.GetPageAsync(new ArticleSearch(null, null, null, now, "rout"), new PageRequest(1, 20))).Items);
    }

    [Fact]
    public async Task EquipmentIsSortedByDisplayOrderAndSearchedByName()
    {
        var repository = new EquipmentRepository(_mongo.NewContext());
        await repository.AddAsync(Equipment("Oreiller mémoire", 2));
        await repository.AddAsync(Equipment("Masque de nuit", 1));
        await repository.AddAsync(Equipment("Oreiller plume", 2));

        var all = await repository.GetPageAsync(null, new PageRequest(1, 20));
        Assert.Equal(new[] { "Masque de nuit", "Oreiller mémoire", "Oreiller plume" }, all.Items.Select(e => e.Name));

        var pillows = await repository.GetPageAsync("OREILLER", new PageRequest(1, 1));
        Assert.Equal(2, pillows.TotalCount);
        Assert.Equal("Oreiller mémoire", Assert.Single(pillows.Items).Name);
    }

    [Fact]
    public async Task TheAdministrationFiltersUsersAndComputesBalancesInMongo()
    {
        var context = _mongo.NewContext();
        var users = new UserRepository(context);
        var admin = new AdminUserRepository(context);
        var credits = new CreditTransactionRepository(context);
        var now = DateTime.UtcNow;
        var alice = new User { Email = "alice@exemple.test" };
        var bob = new User { Email = "bob@exemple.test", Role = Roles.Administrateur };
        var carl = new User { Email = "carl@autre.test", LockoutEnd = DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc) };
        await users.AddAsync(alice);
        await users.AddAsync(bob);
        await users.AddAsync(carl);
        await credits.AddAsync(alice.Id!, CreditTransactionType.FreeGrant, 10);
        await credits.AddAsync(alice.Id!, CreditTransactionType.Spend, -1);
        await new ReportRepository(context).AddAsync(new Report { UserId = alice.Id });

        var page = new PageRequest(1, 20);
        Assert.Equal(new[] { "alice@exemple.test", "bob@exemple.test" },
            (await admin.GetUsersPageAsync(new UserSearch("EXEMPLE", null, null, now), page)).Items.Select(u => u.Email));
        Assert.Equal("bob@exemple.test",
            Assert.Single((await admin.GetUsersPageAsync(new UserSearch(null, Roles.Administrateur, null, now), page)).Items).Email);
        Assert.Equal("carl@autre.test",
            Assert.Single((await admin.GetUsersPageAsync(new UserSearch(null, null, true, now), page)).Items).Email);
        Assert.Equal(2, (await admin.GetUsersPageAsync(new UserSearch(null, null, false, now), page)).TotalCount);

        var ids = new[] { alice.Id!, bob.Id! };
        var balances = await admin.GetBalancesAsync(ids);
        Assert.Equal(9, balances[alice.Id!]);
        Assert.False(balances.ContainsKey(bob.Id!));
        Assert.Equal(1, (await admin.GetReportCountsAsync(ids))[alice.Id!]);
        Assert.Equal("bob@exemple.test", (await admin.GetEmailsAsync(ids))[bob.Id!]);
    }

    [Fact]
    public async Task TheAdministrationFiltersTransactionsAndReports()
    {
        var context = _mongo.NewContext();
        var admin = new AdminUserRepository(context);
        var credits = new CreditTransactionRepository(context);
        var userId = NewId();
        var otherId = NewId();
        await credits.AddAsync(userId, CreditTransactionType.FreeGrant, 10);
        await credits.AddAsync(userId, CreditTransactionType.Spend, -1);
        await credits.AddAsync(otherId, CreditTransactionType.FreeGrant, 10);
        var reports = new ReportRepository(context);
        await reports.AddAsync(new Report { UserId = userId, CreatedAt = new DateTime(2026, 2, 10, 23, 30, 0, DateTimeKind.Utc) });
        await reports.AddAsync(new Report { UserId = userId, CreatedAt = new DateTime(2026, 2, 11, 0, 30, 0, DateTimeKind.Utc) });
        var page = new PageRequest(1, 20);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.Equal(2, (await admin.GetTransactionsPageAsync(userId, null, null, null, page)).TotalCount);
        Assert.Equal(-1, Assert.Single((await admin.GetTransactionsPageAsync(userId, CreditTransactionType.Spend, null, null, page)).Items).Amount);
        Assert.Equal(2, (await admin.GetTransactionsPageAsync(null, CreditTransactionType.FreeGrant, today, today, page)).TotalCount);
        Assert.Equal(0, (await admin.GetTransactionsPageAsync(null, null, today.AddDays(1), null, page)).TotalCount);
        Assert.Equal(0, (await admin.GetTransactionsPageAsync("pas-un-identifiant", null, null, null, page)).TotalCount);

        var tenth = new DateOnly(2026, 2, 10);
        Assert.Equal(1, (await admin.GetReportsPageAsync(userId, tenth, tenth, page)).TotalCount);
        Assert.Equal(1, (await reports.GetPageByUserAsync(userId, tenth.AddDays(1), null, page)).TotalCount);
        Assert.Equal(0, (await admin.GetReportsPageAsync(otherId, null, null, page)).TotalCount);
    }

    [Fact]
    public async Task OrdersAndCreditHistoryAreFilteredByStatusAndType()
    {
        var context = _mongo.NewContext();
        var orders = new OrderRepository(context);
        var credits = new CreditTransactionRepository(context);
        var userId = NewId();
        await orders.AddAsync(new Order { UserId = userId, StripeSessionId = "cs_1", Status = OrderStatus.Paid });
        await orders.AddAsync(new Order { UserId = userId, StripeSessionId = "cs_2", Status = OrderStatus.Failed });
        await orders.AddAsync(new Order { UserId = userId, StripeSessionId = "cs_3", Status = OrderStatus.Pending });
        await credits.AddAsync(userId, CreditTransactionType.FreeGrant, 10);
        await credits.AddAsync(userId, CreditTransactionType.Spend, -1);
        var page = new PageRequest(1, 20);

        Assert.Equal("cs_2", Assert.Single((await orders.GetPageByUserAsync(userId, OrderStatus.Failed, page)).Items).StripeSessionId);
        Assert.Equal(3, (await orders.GetPageByUserAsync(userId, null, page)).TotalCount);
        Assert.Equal(CreditTransactionType.Spend,
            Assert.Single((await credits.GetPageByUserAsync(userId, CreditTransactionType.Spend, page)).Items).Type);
    }

    [Fact]
    public async Task IndexesForFilteredAndSortedFieldsAreCreated()
    {
        var context = _mongo.NewContext();
        await new ReportRepository(context).EnsureIndexesAsync();
        await new EquipmentRepository(context).EnsureIndexesAsync();
        await new OrderRepository(context).EnsureIndexesAsync();
        await new CreditTransactionRepository(context).EnsureIndexesAsync();
        await new ArticleRepository(context).EnsureIndexesAsync();
        await new UserRepository(context).EnsureIndexesAsync();

        Assert.Contains("ix_reports_user_created", await IndexNamesAsync(context.Reports));
        Assert.Contains("ix_equipment_display_order_name", await IndexNamesAsync(context.Equipments));
        Assert.Contains("ix_orders_user_status_created", await IndexNamesAsync(context.Orders));
        Assert.Contains("ix_credit_transactions_user_type_created", await IndexNamesAsync(context.CreditTransactions));
        Assert.Contains("ix_articles_type_published", await IndexNamesAsync(context.Articles));
        Assert.Contains("ix_users_role_email", await IndexNamesAsync(context.Users));

        await new ReportRepository(context).EnsureIndexesAsync();
    }

    private static async Task<List<string>> IndexNamesAsync<T>(IMongoCollection<T> collection)
    {
        var indexes = await (await collection.Indexes.ListAsync()).ToListAsync();
        return indexes.Select(index => index["name"].AsString).ToList();
    }

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    private static SleepEntry Night(string userId, DateOnly date) => new()
    {
        UserId = userId,
        Date = date,
        BedTime = date.AddDays(-1).ToDateTime(new TimeOnly(22, 0)),
        WakeTime = date.ToDateTime(new TimeOnly(6, 0)),
        QualityRating = 8,
        RefreshmentRating = 8
    };

    private static Article Article(string title, ArticleType type, DateTime publishedAt) => new()
    {
        Title = title,
        Tags = type == ArticleType.Conseil ? "écrans,routine" : "café",
        Slug = Guid.NewGuid().ToString("N"),
        Type = type,
        Body = "Contenu",
        PublishedAt = publishedAt
    };

    private static Equipment Equipment(string name, int displayOrder) => new()
    {
        Name = name,
        Description = "Description",
        AffiliateUrl = "https://exemple.test/produit",
        DisplayOrder = displayOrder
    };
}
