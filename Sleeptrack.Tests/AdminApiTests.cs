using Sleeptrack.Models;

namespace Sleeptrack.Tests;

/// <summary>Tests de l'administration.</summary>
public class AdminApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public AdminApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ALockedAccountCanNoLongerLogInAndItsTokenIsRefused()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var email = Api.NewEmail();
        var user = _factory.CreateClient();
        var registered = await (await user.PostAsJsonAsync("/api/auth/register", Api.Registration(email))).ReadJsonAsync();
        user.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", registered.GetProperty("token").GetString());
        var userId = registered.GetProperty("user").GetProperty("id").GetString();

        var locked = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/lock", new { locked = true });
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        Assert.True((await locked.ReadJsonAsync()).GetProperty("isLocked").GetBoolean());

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/users/me")).StatusCode);
        var login = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Api.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await admin.PutAsJsonAsync($"/api/admin/users/{userId}/lock", new { locked = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Api.Password })).StatusCode);
    }

    [Fact]
    public async Task AnAdministratorCannotLockTheirOwnAccount()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var adminId = await admin.GetUserIdAsync();

        var response = await admin.PutAsJsonAsync($"/api/admin/users/{adminId}/lock", new { locked = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Vous ne pouvez pas verrouiller votre propre compte.", (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task TheUserListShowsBalanceReportsAndTheCurrentAccount()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var adminId = await admin.GetUserIdAsync();
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();
        await user.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await user.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" });

        var users = (await (await admin.GetAsync("/api/admin/users?pageSize=100")).ReadJsonAsync()).GetProperty("items").EnumerateArray().ToList();

        var listedUser = Assert.Single(users, item => item.GetProperty("id").GetString() == userId);
        Assert.Equal(9, listedUser.GetProperty("creditBalance").GetInt32());
        Assert.Equal(1, listedUser.GetProperty("reportCount").GetInt32());
        Assert.False(listedUser.GetProperty("isCurrentUser").GetBoolean());
        Assert.True(Assert.Single(users, item => item.GetProperty("id").GetString() == adminId)
            .GetProperty("isCurrentUser").GetBoolean());
    }

    [Fact]
    public async Task TransactionsAndReportsAreListedForAdministratorsOnly()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();
        await user.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await user.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" });

        var transactions = (await (await admin.GetAsync($"/api/admin/transactions?userId={userId}")).ReadJsonAsync()).GetProperty("items");
        var reports = (await (await admin.GetAsync($"/api/admin/reports?userId={userId}")).ReadJsonAsync()).GetProperty("items");

        var spend = Assert.Single(transactions.EnumerateArray(), item =>
            item.GetProperty("userId").GetString() == userId && item.GetProperty("type").GetString() == "Spend");
        Assert.Equal("Dépense", spend.GetProperty("typeLabel").GetString());
        Assert.False(string.IsNullOrEmpty(spend.GetProperty("userEmail").GetString()));
        var report = Assert.Single(reports.EnumerateArray(), item => item.GetProperty("userId").GetString() == userId);
        Assert.Equal("2026-01-01", report.GetProperty("dateRangeStart").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/transactions")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/reports")).StatusCode);
    }

    [Fact]
    public async Task TheExportContainsOnlyTheUsersOwnData()
    {
        var user = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();
        await user.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await user.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate));
        await other.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate.AddDays(1)));

        var response = await user.GetAsync("/api/users/me/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("sleeptrack-export-", response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));

        var export = await response.ReadJsonAsync();
        var raw = export.GetRawText();
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pdfPath", raw, StringComparison.OrdinalIgnoreCase);
        Assert.Single(export.GetProperty("sleepEntries").EnumerateArray());
        Assert.Single(export.GetProperty("habitEntries").EnumerateArray());
        Assert.Single(export.GetProperty("sleepScores").EnumerateArray());
        Assert.Equal("FreeGrant", Assert.Single(export.GetProperty("creditTransactions").EnumerateArray())
            .GetProperty("type").GetString());
        Assert.Equal("2026-01-15", export.GetProperty("sleepEntries")[0].GetProperty("date").GetString());
    }

    [Fact]
    public async Task TheExportRequiresAToken()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/users/me/export")).StatusCode);
    }
}
