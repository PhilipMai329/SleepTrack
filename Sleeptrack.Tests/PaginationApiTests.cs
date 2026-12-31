using MongoDB.Bson;
using Sleeptrack.Models;

namespace Sleeptrack.Tests;

/// <summary>Tests de la pagination.</summary>
public class PaginationApiTests : IClassFixture<SleeptrackApiFactory>
{
    private static readonly DateOnly Day = new(2026, 1, 1);

    private readonly SleeptrackApiFactory _factory;

    public PaginationApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ListsReturnTwentyItemsByDefaultWithTheTotalCount()
    {
        var client = await _factory.CreateUserClientAsync();
        await AddNightsAsync(client, 25);

        var first = await PageAsync(client, "/api/sleep-entries");

        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.Equal(20, first.GetProperty("pageSize").GetInt32());
        Assert.Equal(25, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(20, first.GetProperty("items").GetArrayLength());

        var second = await PageAsync(client, "/api/sleep-entries?page=2&pageSize=20");
        Assert.Equal(5, second.GetProperty("items").GetArrayLength());
        Assert.Equal("2026-01-01", Dates(second).Last());
    }

    [Fact]
    public async Task NoListReturnsMoreThanOneHundredItems()
    {
        var client = await _factory.CreateUserClientAsync();
        await AddNightsAsync(client, 101);

        var page = await PageAsync(client, "/api/sleep-entries?pageSize=100");

        Assert.Equal(100, page.GetProperty("items").GetArrayLength());
        Assert.Equal(101, page.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("fr", "La taille de page doit être entre 1 et 100.")]
    [InlineData("en", "The page size must be between 1 and 100.")]
    [InlineData("es", "El tamaño de página debe estar entre 1 y 100.")]
    public async Task APageSizeAboveOneHundredIsRefusedWithATranslatedMessage(string language, string message)
    {
        var client = await _factory.CreateUserClientAsync();

        var response = await client.SendAsync(HttpMethod.Get, "/api/sleep-entries?pageSize=101", null, language);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Theory]
    [InlineData("fr", "Le numéro de page doit être 1 ou plus.")]
    [InlineData("en", "The page number must be 1 or more.")]
    [InlineData("es", "El número de página debe ser 1 o más.")]
    public async Task APageBelowOneIsRefusedWithATranslatedMessage(string language, string message)
    {
        var response = await _factory.CreateClient().SendAsync(HttpMethod.Get, "/api/equipment?page=0", null, language);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Theory]
    [InlineData("/api/sleep-entries")]
    [InlineData("/api/habit-entries")]
    [InlineData("/api/reports")]
    [InlineData("/api/orders")]
    [InlineData("/api/credits")]
    [InlineData("/api/articles")]
    [InlineData("/api/equipment")]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/articles")]
    [InlineData("/api/admin/equipment")]
    [InlineData("/api/admin/transactions")]
    [InlineData("/api/admin/reports")]
    public async Task EveryListValidatesThePageSize(string url)
    {
        var admin = await _factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(url + "?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url + "?pageSize=100")).StatusCode);
    }

    [Fact]
    public async Task NightsAreFilteredByDate()
    {
        var client = await _factory.CreateUserClientAsync();
        await AddNightsAsync(client, 10);

        var page = await PageAsync(client, "/api/sleep-entries?from=2026-01-03&to=2026-01-05");

        Assert.Equal(new[] { "2026-01-05", "2026-01-04", "2026-01-03" }, Dates(page));
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task HabitDaysAreFilteredByDate()
    {
        var client = await _factory.CreateUserClientAsync();
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Day.AddDays(i)));
        }

        var page = await PageAsync(client, "/api/habit-entries?from=2026-01-04");

        Assert.Equal(new[] { "2026-01-05", "2026-01-04" }, Dates(page));
    }

    [Fact]
    public async Task ReportsAreFilteredByCreationDate()
    {
        var client = await _factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" })).StatusCode);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var createdToday = await PageAsync(client, $"/api/reports?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        var createdTomorrow = await PageAsync(client, $"/api/reports?from={today.AddDays(1):yyyy-MM-dd}");

        Assert.Equal(1, createdToday.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, createdTomorrow.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task OrdersAreFilteredByStatus()
    {
        var client = await _factory.CreateUserClientAsync();
        var userId = await client.GetUserIdAsync();
        lock (_factory.Store.Gate)
        {
            foreach (var status in new[] { OrderStatus.Pending, OrderStatus.Paid, OrderStatus.Paid, OrderStatus.Failed })
            {
                _factory.Store.Orders.Add(new Order
                {
                    Id = NewId(), UserId = userId, StripeSessionId = "cs_" + NewId(), Status = status, AmountUsd = 10m, CreditsGranted = 30
                });
            }
        }

        var paid = await PageAsync(client, "/api/orders?status=Paid");
        var failed = await PageAsync(client, "/api/orders?status=Failed");

        Assert.Equal(2, paid.GetProperty("totalCount").GetInt32());
        Assert.All(paid.GetProperty("items").EnumerateArray(), order => Assert.Equal("Paid", order.GetProperty("status").GetString()));
        Assert.Equal("Failed", Assert.Single(failed.GetProperty("items").EnumerateArray()).GetProperty("status").GetString());
        Assert.Equal(4, (await PageAsync(client, "/api/orders")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task CreditHistoryIsFilteredByType()
    {
        var client = await _factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await client.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" });

        var credits = await (await client.GetAsync("/api/credits?type=Spend")).ReadJsonAsync();

        Assert.Equal(9, credits.GetProperty("balance").GetInt32());
        var history = credits.GetProperty("transactions");
        Assert.Equal(1, history.GetProperty("totalCount").GetInt32());
        Assert.Equal("Spend", Assert.Single(history.GetProperty("items").EnumerateArray()).GetProperty("type").GetString());
    }

    [Fact]
    public async Task PublicArticlesAreFilteredByTypeAndSearchedByTitle()
    {
        var token = Token();
        AddArticle($"Conseil {token}", ArticleType.Conseil, DateTime.UtcNow.AddDays(-1));
        AddArticle($"Blog {token}", ArticleType.Blog, DateTime.UtcNow.AddDays(-2));
        AddArticle($"Programmé {token}", ArticleType.Conseil, DateTime.UtcNow.AddDays(2));
        var visitor = _factory.CreateClient();

        var found = await PageAsync(visitor, $"/api/articles?title={token.ToUpperInvariant()}");
        var tips = await PageAsync(visitor, $"/api/articles?title={token}&type=Conseil");

        Assert.Equal(new[] { $"Conseil {token}", $"Blog {token}" }, Titles(found));
        Assert.Equal(new[] { $"Conseil {token}" }, Titles(tips));

        var tag = $"tag{token}";
        AddArticle($"Avec tag {token}", ArticleType.Blog, DateTime.UtcNow.AddDays(-3), $"routine,{tag}");
        var tagged = await PageAsync(visitor, $"/api/articles?tag={tag.ToUpperInvariant()}");
        Assert.Equal(new[] { $"Avec tag {token}" }, Titles(tagged));
    }

    [Fact]
    public async Task PublicEquipmentIsSearchedByName()
    {
        var token = Token();
        AddEquipment($"Oreiller {token}", 2);
        AddEquipment($"Masque {token}", 1);

        var all = await PageAsync(_factory.CreateClient(), $"/api/equipment?name={token}");
        var pillow = await PageAsync(_factory.CreateClient(), $"/api/equipment?name=oreiller {token}");

        Assert.Equal(new[] { $"Masque {token}", $"Oreiller {token}" }, Names(all));
        Assert.Equal(new[] { $"Oreiller {token}" }, Names(pillow));
    }

    [Fact]
    public async Task AdminUsersAreSearchedByEmailAndFilteredByRoleAndLock()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var token = Token();
        var plain = await RegisterAsync($"plain-{token}@test.local");
        var promoted = await RegisterAsync($"promoted-{token}@test.local");
        var locked = await RegisterAsync($"locked-{token}@test.local");
        _factory.SetRole(promoted, Roles.Administrateur);
        await admin.PutAsJsonAsync($"/api/admin/users/{locked}/lock", new { locked = true });

        var byEmail = await PageAsync(admin, $"/api/admin/users?email={token.ToUpperInvariant()}");
        var admins = await PageAsync(admin, $"/api/admin/users?email={token}&role={Roles.Administrateur}");
        var lockedOnly = await PageAsync(admin, $"/api/admin/users?email={token}&locked=true");
        var active = await PageAsync(admin, $"/api/admin/users?email={token}&locked=false");

        Assert.Equal(3, byEmail.GetProperty("totalCount").GetInt32());
        Assert.Equal(new[] { promoted }, Ids(admins));
        Assert.Equal(new[] { locked }, Ids(lockedOnly));
        Assert.Equal(new[] { plain, promoted }, Ids(active));
        Assert.All(byEmail.GetProperty("items").EnumerateArray(), user => Assert.Equal(10, user.GetProperty("creditBalance").GetInt32()));
    }

    [Fact]
    public async Task AdminArticlesAreSearchedByTitleAndFilteredByPublication()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var token = Token();
        AddArticle($"Publié {token}", ArticleType.Conseil, DateTime.UtcNow.AddDays(-1));
        AddArticle($"À venir {token}", ArticleType.Conseil, DateTime.UtcNow.AddDays(1));

        var all = await PageAsync(admin, $"/api/admin/articles?title={token}");
        var published = await PageAsync(admin, $"/api/admin/articles?title={token}&status=Published");
        var scheduled = await PageAsync(admin, $"/api/admin/articles?title={token}&status=Scheduled");

        Assert.Equal(2, all.GetProperty("totalCount").GetInt32());
        Assert.Equal(new[] { $"Publié {token}" }, Titles(published));
        Assert.Equal(new[] { $"À venir {token}" }, Titles(scheduled));

        AddArticle($"Blog {token}", ArticleType.Blog, DateTime.UtcNow.AddDays(-2));
        var blogs = await PageAsync(admin, $"/api/admin/articles?title={token}&type=Blog");
        Assert.Equal(new[] { $"Blog {token}" }, Titles(blogs));
    }

    [Fact]
    public async Task AdminEquipmentIsSearchedByNameAndReservedToAdministrators()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var user = await _factory.CreateUserClientAsync();
        var token = Token();
        AddEquipment($"Lampe {token}", 1);
        AddEquipment($"Veilleuse {token}", 2);

        var lamps = await PageAsync(admin, $"/api/admin/equipment?name=lampe {token}");

        Assert.Equal(new[] { $"Lampe {token}" }, Names(lamps));
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/equipment")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/admin/equipment")).StatusCode);
    }

    [Fact]
    public async Task AdminTransactionsAreFilteredByUserTypeAndDate()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();
        await user.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await user.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var mine = await PageAsync(admin, $"/api/admin/transactions?userId={userId}");
        var spend = await PageAsync(admin, $"/api/admin/transactions?userId={userId}&type=Spend");
        var todayOnly = await PageAsync(admin, $"/api/admin/transactions?userId={userId}&from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        var tomorrow = await PageAsync(admin, $"/api/admin/transactions?userId={userId}&from={today.AddDays(1):yyyy-MM-dd}");

        Assert.Equal(2, mine.GetProperty("totalCount").GetInt32());
        var item = Assert.Single(spend.GetProperty("items").EnumerateArray());
        Assert.Equal("Dépense", item.GetProperty("typeLabel").GetString());
        Assert.False(string.IsNullOrEmpty(item.GetProperty("userEmail").GetString()));
        Assert.Equal(2, todayOnly.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, tomorrow.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task AdminReportsAreFilteredByUserAndDate()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var user = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();
        foreach (var client in new[] { user, other })
        {
            await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
            await client.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" });
        }
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var mine = await PageAsync(admin, $"/api/admin/reports?userId={userId}");
        var tomorrow = await PageAsync(admin, $"/api/admin/reports?userId={userId}&from={today.AddDays(1):yyyy-MM-dd}");

        var report = Assert.Single(mine.GetProperty("items").EnumerateArray());
        Assert.Equal(userId, report.GetProperty("userId").GetString());
        Assert.Equal("2026-01-01", report.GetProperty("dateRangeStart").GetString());
        Assert.Equal(0, tomorrow.GetProperty("totalCount").GetInt32());
    }

    private static async Task<JsonElement> PageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    private static async Task AddNightsAsync(HttpClient client, int count)
    {
        for (var i = 0; i < count; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Day.AddDays(i)))).StatusCode);
        }
    }

    private async Task<string> RegisterAsync(string email)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", Api.Registration(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadJsonAsync()).GetProperty("user").GetProperty("id").GetString()!;
    }

    private void AddArticle(string title, ArticleType type, DateTime publishedAt, string? tags = null)
    {
        lock (_factory.Store.Gate)
        {
            _factory.Store.Articles.Add(new Article
            {
                Id = NewId(), Title = title, Slug = NewId(), Type = type, Body = "Contenu", PublishedAt = publishedAt, Tags = tags
            });
        }
    }

    private void AddEquipment(string name, int displayOrder)
    {
        lock (_factory.Store.Gate)
        {
            _factory.Store.Equipment.Add(new Equipment
            {
                Id = NewId(), Name = name, Description = "Description", AffiliateUrl = "https://exemple.test/produit",
                DisplayOrder = displayOrder
            });
        }
    }

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    private static string Token() => Guid.NewGuid().ToString("N")[..10];

    private static List<string> Items(JsonElement page, string property) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty(property).GetString()!).ToList();

    private static List<string> Dates(JsonElement page) => Items(page, "date");
    private static List<string> Titles(JsonElement page) => Items(page, "title");
    private static List<string> Names(JsonElement page) => Items(page, "name");
    private static List<string> Ids(JsonElement page) => Items(page, "id");
}
