namespace Sleeptrack.Tests;

/// <summary>Tests des requêtes simultanées.</summary>
public class ConcurrencyTests : IClassFixture<SleeptrackApiFactory>
{
    private const int Attempts = 10;

    private readonly SleeptrackApiFactory _factory;

    public ConcurrencyTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SimultaneousRegistrationsCreateASingleAccount()
    {
        var email = Api.NewEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, Attempts).Select(_ =>
            _factory.CreateClient().PostAsJsonAsync("/api/auth/register", Api.Registration(email))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var rejected in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.Contains("Cette adresse courriel est déjà utilisée.", (await rejected.ReadJsonAsync()).ErrorMessages());
        }

        lock (_factory.Store.Gate)
        {
            var user = Assert.Single(_factory.Store.Users, item => item.Email == email);
            Assert.Single(_factory.Store.CreditTransactions, item => item.UserId == user.Id);
        }
    }

    [Fact]
    public async Task SimultaneousNightsForTheSameDateCreateASingleEntryAndScore()
    {
        var client = await _factory.CreateUserClientAsync();
        var userId = await client.GetUserIdAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, Attempts).Select(_ =>
            client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var rejected in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.Contains("Une entrée de sommeil existe déjà pour cette date.", (await rejected.ReadJsonAsync()).ErrorMessages());
        }

        lock (_factory.Store.Gate)
        {
            Assert.Single(_factory.Store.SleepEntries, item => item.UserId == userId);
            Assert.Single(_factory.Store.SleepScores, item => item.UserId == userId);
        }
    }

    [Fact]
    public async Task SimultaneousHabitsForTheSameDateCreateASingleEntry()
    {
        var client = await _factory.CreateUserClientAsync();
        var userId = await client.GetUserIdAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        var responses = await Task.WhenAll(Enumerable.Range(0, Attempts).Select(_ =>
            client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode));

        lock (_factory.Store.Gate)
        {
            Assert.Single(_factory.Store.HabitEntries, item => item.UserId == userId);
            var score = Assert.Single(_factory.Store.SleepScores, item => item.UserId == userId);
            Assert.Equal(100, score.HabitScore);
        }
    }

    [Fact]
    public async Task ANightAndItsHabitsSentTogetherShareOneScore()
    {
        var client = await _factory.CreateUserClientAsync();
        var userId = await client.GetUserIdAsync();

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate)),
            client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        lock (_factory.Store.Gate)
        {
            Assert.Single(_factory.Store.SleepScores, item => item.UserId == userId && item.Date == Api.ReferenceDate);
        }
    }
}
