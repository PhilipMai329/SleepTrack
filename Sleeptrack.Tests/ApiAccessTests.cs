namespace Sleeptrack.Tests;

/// <summary>Tests des accès à l'API.</summary>
public class ApiAccessTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public ApiAccessTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerListsEveryApiRouteAndTheBearerScheme()
    {
        var response = await _factory.CreateClient().GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var document = await response.ReadJsonAsync();
        var paths = document.GetProperty("paths").EnumerateObject().Select(path => path.Name).ToList();
        string[] expected =
        [
            "/api/auth/register", "/api/auth/login", "/api/users/me",
            "/api/sleep-entries", "/api/sleep-entries/{id}",
            "/api/habit-entries", "/api/habit-entries/{id}",
            "/api/scores", "/api/scores/latest", "/api/scores/summary", "/api/scores/{date}",
            "/api/reports", "/api/reports/{id}", "/api/reports/{id}/pdf", "/api/reports/{id}/email",
            "/api/credits", "/api/orders", "/api/orders/{id}",
            "/api/admin/users", "/api/admin/users/{id}/role", "/api/admin/users/{id}/lock",
            "/api/admin/transactions", "/api/admin/reports",
            "/api/users/me/export", "/api/auth/forgot-password", "/api/auth/reset-password", "/api/orders/credit-pack", "/api/orders/checkout", "/api/orders/{id}/cancel",
            "/api/friends", "/api/friends/requests", "/api/friends/requests/{id}/accept", "/api/friends/requests/{id}/decline",
            "/api/friends/{id}",
            "/api/messages/unread-count", "/api/messages/{friendId}", "/api/messages/{friendId}/read"
        ];
        foreach (var path in expected)
        {
            Assert.Contains(path, paths);
        }

        Assert.True(document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }

    [Fact]
    public async Task SwaggerUiIsServed()
    {
        var response = await _factory.CreateClient().GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/users/me")]
    [InlineData("/api/sleep-entries")]
    [InlineData("/api/habit-entries")]
    [InlineData("/api/scores/latest")]
    [InlineData("/api/reports")]
    [InlineData("/api/credits")]
    [InlineData("/api/orders")]
    [InlineData("/api/friends")]
    [InlineData("/api/friends/requests")]
    [InlineData("/api/messages/unread-count")]
    public async Task DataRoutesRequireAToken(string url)
    {
        var response = await _factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginReturnsATokenForTheRegisteredAccount()
    {
        var client = _factory.CreateClient();
        var email = Api.NewEmail();
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email))).StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = email.ToUpperInvariant(), password = Api.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var body = await login.ReadJsonAsync();
        Assert.Equal(email, body.GetProperty("user").GetProperty("email").GetString());
        Assert.False(body.GetProperty("user").TryGetProperty("passwordHash", out _));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me")).StatusCode);
    }

    [Fact]
    public async Task WrongPasswordIsRefusedWithATranslatedMessage()
    {
        var client = _factory.CreateClient();
        var email = Api.NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email));

        var response = await client.SendAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = "mauvais-mot-de-passe" }, "es");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.Equal("No se pudo iniciar sesión. Comprueba tus credenciales o inténtalo más tarde.",
            problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task AnEmailAddressCanOnlyBeRegisteredOnce()
    {
        var client = _factory.CreateClient();
        var email = Api.NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email));

        var response = await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Cette adresse courriel est déjà utilisée.", (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task UsersCannotReadOrChangeEachOthersData()
    {
        var alice = await _factory.CreateUserClientAsync();
        var bob = await _factory.CreateUserClientAsync();

        var night = await (await alice.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate))).ReadJsonAsync();
        var nightUrl = $"/api/sleep-entries/{night.GetProperty("id").GetString()}";
        var habit = await (await alice.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate))).ReadJsonAsync();
        var habitUrl = $"/api/habit-entries/{habit.GetProperty("id").GetString()}";
        var report = await (await alice.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" })).ReadJsonAsync();
        var reportUrl = $"/api/reports/{report.GetProperty("id").GetString()}";

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(nightUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PutAsJsonAsync(nightUrl, Api.Night(Api.ReferenceDate, wakeHour: 9))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync(nightUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(habitUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync(habitUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(reportUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync(reportUrl + "/pdf")).StatusCode);

        Assert.Empty((await (await bob.GetAsync("/api/sleep-entries")).ReadJsonAsync()).GetProperty("items").EnumerateArray());
        Assert.Empty((await (await bob.GetAsync("/api/habit-entries")).ReadJsonAsync()).GetProperty("items").EnumerateArray());
        Assert.Empty((await (await bob.GetAsync("/api/scores")).ReadJsonAsync()).EnumerateArray());
        Assert.Empty((await (await bob.GetAsync("/api/reports")).ReadJsonAsync()).GetProperty("items").EnumerateArray());

        var aliceNight = await (await alice.GetAsync(nightUrl)).ReadJsonAsync();
        Assert.Equal("2026-01-15T06:00:00", aliceNight.GetProperty("wakeTime").GetString());
        Assert.Equal(HttpStatusCode.OK, (await alice.GetAsync(habitUrl)).StatusCode);
    }
}
