using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests de l'API du tableau de bord.</summary>
public class DashboardReactApiTests : IClassFixture<SleeptrackApiFactory>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly SleeptrackApiFactory _factory;

    public DashboardReactApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("fr", "Tableau de bord", "Mascotte : {0}. {1}")]
    [InlineData("en", "Dashboard", "Mascot: {0}. {1}")]
    [InlineData("es", "Panel", "Mascota: {0}. {1}")]
    public async Task TextsComeFromTheResxInTheRequestedLanguageWithoutAToken(string language, string title, string mascotLabel)
    {
        var client = _factory.CreateClient();

        var response = await client.SendAsync(HttpMethod.Get, "/api/texts", null, language);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal(language, body.GetProperty("language").GetString());
        var texts = body.GetProperty("texts");
        Assert.Equal(title, texts.GetProperty("Dashboard_Title").GetString());
        Assert.Equal(mascotLabel, texts.GetProperty("Mascot_AriaLabel").GetString());
    }

    [Fact]
    public async Task AnUnsupportedLanguageFallsBackToFrench()
    {
        var response = await _factory.CreateClient().SendAsync(HttpMethod.Get, "/api/texts", null, "de");

        var body = await response.ReadJsonAsync();
        Assert.Equal("fr", body.GetProperty("language").GetString());
        Assert.Equal("Tableau de bord", body.GetProperty("texts").GetProperty("Dashboard_Title").GetString());
    }

    [Fact]
    public async Task AnOldMvcCultureCookieDoesNotOverrideTheLanguageChosenInReact()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/texts");
        request.Headers.Add("Cookie", ".AspNetCore.Culture=c%3Des%7Cuic%3Des");
        request.Headers.AcceptLanguage.ParseAdd("en");

        var body = await (await _factory.CreateClient().SendAsync(request)).ReadJsonAsync();

        Assert.Equal("en", body.GetProperty("language").GetString());
    }

    [Fact]
    public async Task NightsGiveTheChartValuesOfTheMvcDashboard()
    {
        var client = await _factory.CreateUserClientAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(today.AddDays(-1), bedHour: 23, wakeHour: 7));
        await client.PostAsJsonAsync("/api/sleep-entries", new
        {
            date = today.ToString("yyyy-MM-dd"),
            bedTime = today.ToDateTime(new TimeOnly(0, 30)).ToString("yyyy-MM-ddTHH:mm:ss"),
            wakeTime = today.ToDateTime(new TimeOnly(8, 0)).ToString("yyyy-MM-ddTHH:mm:ss"),
            sleepOnsetMinutes = 12,
            awakenings = 2,
            qualityRating = 7,
            refreshmentRating = 7
        });
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(today.AddDays(-10)));

        var nights = (await (await client.GetAsync("/api/scores/nights?days=7")).ReadJsonAsync()).EnumerateArray().ToList();

        Assert.Equal(2, nights.Count);
        Assert.Equal(today.AddDays(-1).ToString("yyyy-MM-dd"), nights[0].GetProperty("date").GetString());
        Assert.Equal(8, nights[0].GetProperty("sleepHours").GetDouble());
        Assert.Equal(23, nights[0].GetProperty("bedHour").GetDouble());
        Assert.Equal(7, nights[0].GetProperty("wakeHour").GetDouble());

        Assert.Equal(7.13, nights[1].GetProperty("sleepHours").GetDouble());
        Assert.Equal(24.5, nights[1].GetProperty("bedHour").GetDouble());
        Assert.Equal(8, nights[1].GetProperty("wakeHour").GetDouble());

        var latest = await (await client.GetAsync("/api/scores/latest")).ReadJsonAsync();
        Assert.Equal(latest.GetProperty("score").GetProperty("totalScore").GetInt32(), nights[1].GetProperty("totalScore").GetInt32());

        var fallback = (await (await client.GetAsync("/api/scores/nights?days=12")).ReadJsonAsync()).EnumerateArray().Count();
        Assert.Equal(2, fallback);
    }

    [Fact]
    public async Task NightsRequireAToken()
    {
        var response = await _factory.CreateClient().GetAsync("/api/scores/nights");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SavingANightNotifiesEveryTabOfTheOwnerButNotOtherUsers()
    {
        var owner = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();

        await using var tab1 = await ConnectAsync(owner);
        await using var tab2 = await ConnectAsync(owner);
        await using var otherTab = await ConnectAsync(other);
        var update1 = Listen(tab1);
        var update2 = Listen(tab2);
        var otherUpdate = Listen(otherTab);

        await owner.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        var received = await update1.WaitAsync(Timeout);
        Assert.Equal(received, await update2.WaitAsync(Timeout));
        Assert.Equal("2026-01-15", received.Date);
        Assert.Equal(85, received.TotalScore);
        Assert.Equal("forme", received.MascotId);

        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.False(otherUpdate.IsCompleted);
    }

    [Fact]
    public async Task SavingHabitsAlsoNotifiesEveryTabOfTheOwnerButNotOtherUsers()
    {
        var owner = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();
        await owner.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        await using var tab1 = await ConnectAsync(owner);
        await using var tab2 = await ConnectAsync(owner);
        await using var otherTab = await ConnectAsync(other);
        var update1 = Listen(tab1);
        var update2 = Listen(tab2);
        var otherUpdate = Listen(otherTab);

        await owner.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate));

        var received = await update1.WaitAsync(Timeout);
        Assert.Equal(received, await update2.WaitAsync(Timeout));
        Assert.Equal("2026-01-15", received.Date);

        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.False(otherUpdate.IsCompleted);
    }

    [Fact]
    public async Task TheHubRefusesConnectionsWithoutAValidToken()
    {
        await using var anonymous = BuildConnection(token: null);
        await Assert.ThrowsAnyAsync<Exception>(() => anonymous.StartAsync());

        await using var forged = BuildConnection(token: "pas-un-jeton");
        await Assert.ThrowsAnyAsync<Exception>(() => forged.StartAsync());
    }

    private async Task<HubConnection> ConnectAsync(HttpClient client)
    {
        var connection = BuildConnection(client.DefaultRequestHeaders.Authorization!.Parameter);
        await connection.StartAsync();
        return connection;
    }

    private HubConnection BuildConnection(string? token)
    {
        return new HubConnectionBuilder()
            .WithUrl(new Uri(_factory.Server.BaseAddress, "/hubs/score"), options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                if (token != null) options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
    }

    private static Task<ScoreUpdate> Listen(HubConnection connection)
    {
        var received = new TaskCompletionSource<ScoreUpdate>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<ScoreUpdate>("ScoreUpdated", update => received.TrySetResult(update));
        return received.Task;
    }
}
