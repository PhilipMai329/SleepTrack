namespace Sleeptrack.Tests;

/// <summary>Tests de l'administration des articles.</summary>
public class AdminArticleApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public AdminArticleApiTests(SleeptrackApiFactory factory) => _factory = factory;

    private static object Article(string title, DateTime? publishedAt = null, string? slug = null) => new
    {
        title,
        slug,
        type = "Conseil",
        summary = "  Résumé  ",
        body = "Gardez des heures de coucher régulières.",
        tags = "routine, Routine,  écrans ",
        publishedAt
    };

    [Fact]
    public async Task CreationTakesTheLinkFromTheTitleAndTheAdminAsAuthor()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var title = $"Écrans le soir : 30 minutes {Guid.NewGuid():N}";

        var response = await admin.PostAsJsonAsync("/api/articles", Article(title, slug: "lien-envoye-par-le-navigateur"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadJsonAsync();

        Assert.StartsWith("ecrans-le-soir-30-minutes-", created.GetProperty("slug").GetString());
        Assert.Equal(await admin.GetUserIdAsync(), created.GetProperty("authorUserId").GetString());
        Assert.Equal("Résumé", created.GetProperty("summary").GetString());
        Assert.Equal("routine,écrans", created.GetProperty("tags").GetString());
    }

    [Fact]
    public async Task ASecondArticleWithTheSameTitleGetsANumberedLink()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var title = $"Même titre {Guid.NewGuid():N}";

        var first = await (await admin.PostAsJsonAsync("/api/articles", Article(title))).ReadJsonAsync();
        var second = await (await admin.PostAsJsonAsync("/api/articles", Article(title))).ReadJsonAsync();

        Assert.Equal(first.GetProperty("slug").GetString() + "-2", second.GetProperty("slug").GetString());
    }

    [Fact]
    public async Task AScheduledArticleIsHiddenFromVisitorsButListedForAdmins()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var title = $"Programmé {Guid.NewGuid():N}";
        var created = await (await admin.PostAsJsonAsync("/api/articles", Article(title, DateTime.UtcNow.AddDays(3)))).ReadJsonAsync();
        var id = created.GetProperty("id").GetString();
        var slug = created.GetProperty("slug").GetString();
        var visitor = _factory.CreateClient();

        var publicList = (await (await visitor.GetAsync($"/api/articles?title={title}")).ReadJsonAsync()).GetProperty("items");
        Assert.DoesNotContain(publicList.EnumerateArray(), item => item.GetProperty("id").GetString() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/articles/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/articles/slug/{slug}")).StatusCode);

        var adminList = (await (await admin.GetAsync($"/api/admin/articles?title={title}")).ReadJsonAsync()).GetProperty("items");
        Assert.Contains(adminList.EnumerateArray(), item => item.GetProperty("id").GetString() == id);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/articles/{id}")).StatusCode);
    }

    [Fact]
    public async Task APublishedArticleIsFoundByItsLink()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var created = await (await admin.PostAsJsonAsync("/api/articles", Article($"Publié {Guid.NewGuid():N}"))).ReadJsonAsync();

        var response = await _factory.CreateClient().GetAsync($"/api/articles/slug/{created.GetProperty("slug").GetString()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created.GetProperty("id").GetString(), (await response.ReadJsonAsync()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task EditingKeepsTheLinkAndTheAuthorButChangesThePublicationDate()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var created = await (await admin.PostAsJsonAsync("/api/articles", Article($"Avant {Guid.NewGuid():N}"))).ReadJsonAsync();
        var id = created.GetProperty("id").GetString();
        var newDate = new DateTime(2026, 12, 4, 8, 0, 0, DateTimeKind.Utc);

        var update = await admin.PutAsJsonAsync($"/api/articles/{id}", Article("Nouveau titre", newDate, slug: "autre-lien"));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var after = await (await admin.GetAsync($"/api/articles/{id}")).ReadJsonAsync();
        Assert.Equal("Nouveau titre", after.GetProperty("title").GetString());
        Assert.Equal(created.GetProperty("slug").GetString(), after.GetProperty("slug").GetString());
        Assert.Equal(created.GetProperty("authorUserId").GetString(), after.GetProperty("authorUserId").GetString());
        Assert.Equal(newDate, after.GetProperty("publishedAt").GetDateTime().ToUniversalTime());
    }

    [Fact]
    public async Task OnlyAdminsSeeTheFullList()
    {
        var user = await _factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/articles")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/admin/articles")).StatusCode);
    }
}
