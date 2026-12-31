using Sleeptrack.Models;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests des scores.</summary>
public class ScoreApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public ScoreApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ScoreMatchesTheMvcScoringRulesAndIncludesTheMascot()
    {
        var client = await _factory.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate))).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate))).StatusCode);

        var latest = await (await client.GetAsync("/api/scores/latest")).ReadJsonAsync();
        var score = latest.GetProperty("score");

        Assert.Equal(40, score.GetProperty("durationScore").GetInt32());
        Assert.Equal(30, score.GetProperty("qualityScore").GetInt32());
        Assert.Equal(15, score.GetProperty("routineScore").GetInt32());
        Assert.Equal(85, score.GetProperty("totalScore").GetInt32());
        Assert.Equal(100, score.GetProperty("habitScore").GetInt32());

        var entry = new SleepEntry
        {
            BedTime = new DateTime(2026, 1, 14, 22, 0, 0),
            WakeTime = new DateTime(2026, 1, 15, 6, 0, 0),
            QualityRating = 10,
            RefreshmentRating = 10
        };
        var realMinutes = ScoringService.RealSleepMinutes(entry);
        Assert.Equal(ScoringService.DurationScore(realMinutes, 8m), score.GetProperty("durationScore").GetInt32());
        Assert.Equal(ScoringService.QualityScore(entry, realMinutes), score.GetProperty("qualityScore").GetInt32());
        Assert.Equal(480, score.GetProperty("components").GetProperty("dureeReelleMinutes").GetInt32());

        Assert.Equal("forme", latest.GetProperty("mascot").GetProperty("id").GetString());
        Assert.Equal("En forme", latest.GetProperty("mascot").GetProperty("label").GetString());
        Assert.Equal("forme", score.GetProperty("mascot").GetProperty("id").GetString());

        var byDate = await (await client.GetAsync("/api/scores/2026-01-15")).ReadJsonAsync();
        Assert.Equal(85, byDate.GetProperty("totalScore").GetInt32());
    }

    [Fact]
    public async Task SummaryReturnsTheDashboardFigures()
    {
        var client = await _factory.CreateUserClientAsync();
        var yesterday = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(yesterday));
        await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(yesterday));

        var summary = await (await client.GetAsync("/api/scores/summary?days=30")).ReadJsonAsync();

        Assert.Equal(30, summary.GetProperty("periodDays").GetInt32());
        Assert.Equal(1, summary.GetProperty("nightsInPeriod").GetInt32());
        Assert.Equal(1, summary.GetProperty("habitDaysInPeriod").GetInt32());
        Assert.Equal(85, summary.GetProperty("averageTotal").GetDouble());
        Assert.Equal(100, summary.GetProperty("latestHabitScore").GetInt32());
        Assert.Equal(85, summary.GetProperty("latestScore").GetProperty("totalScore").GetInt32());
        Assert.Equal("forme", summary.GetProperty("mascot").GetProperty("id").GetString());

        var fallback = await (await client.GetAsync("/api/scores/summary?days=12")).ReadJsonAsync();
        Assert.Equal(7, fallback.GetProperty("periodDays").GetInt32());
    }

    [Fact]
    public async Task WithoutNightsTheWelcomeMascotIsTranslated()
    {
        var client = await _factory.CreateUserClientAsync();

        var latest = await (await client.SendAsync(HttpMethod.Get, "/api/scores/latest", null, "en")).ReadJsonAsync();

        Assert.Equal(JsonValueKind.Null, latest.GetProperty("score").ValueKind);
        Assert.Equal("accueil", latest.GetProperty("mascot").GetProperty("id").GetString());
        Assert.Equal("Welcome", latest.GetProperty("mascot").GetProperty("label").GetString());
    }

    [Fact]
    public async Task ChangingTheSleepGoalRecalculatesTheScores()
    {
        var client = await _factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        var response = await client.PutAsJsonAsync("/api/users/me", new
        {
            dateOfBirth = "2000-05-12",
            timeZone = "America/Toronto",
            targetSleepHours = 10m
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var latest = await (await client.GetAsync("/api/scores/latest")).ReadJsonAsync();
        Assert.Equal(15, latest.GetProperty("score").GetProperty("durationScore").GetInt32());
    }

    [Fact]
    public async Task EditingAndDeletingANightUpdatesItsScore()
    {
        var client = await _factory.CreateUserClientAsync();
        var night = await (await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate))).ReadJsonAsync();
        var url = $"/api/sleep-entries/{night.GetProperty("id").GetString()}";

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(url, Api.Night(Api.ReferenceDate, bedHour: 22, wakeHour: 3))).StatusCode);
        var edited = await (await client.GetAsync("/api/scores/2026-01-15")).ReadJsonAsync();
        Assert.Equal(0, edited.GetProperty("durationScore").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url)).StatusCode);
        Assert.Empty((await (await client.GetAsync("/api/scores")).ReadJsonAsync()).EnumerateArray());
    }

    [Fact]
    public async Task InvalidValuesReturnTranslatedValidationMessages()
    {
        var client = await _factory.CreateUserClientAsync();

        var response = await client.SendAsync(HttpMethod.Post, "/api/sleep-entries",
            Api.Night(Api.ReferenceDate, quality: 11), "en");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("The quality rating must be between 1 and 10.", (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task WakeUpBeforeBedtimeIsRejectedInTheRequestLanguage()
    {
        var client = await _factory.CreateUserClientAsync();
        var night = new
        {
            date = "2026-01-15",
            bedTime = "2026-01-15T07:00:00",
            wakeTime = "2026-01-14T23:00:00",
            qualityRating = 5,
            refreshmentRating = 5
        };

        var response = await client.SendAsync(HttpMethod.Post, "/api/sleep-entries", night, "es");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("La hora de despertar debe ser posterior a la hora de acostarse.",
            (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task OnlyOneNightAndOneHabitEntryPerDate()
    {
        var client = await _factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate));

        var night = await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        var habit = await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate));

        Assert.Equal(HttpStatusCode.BadRequest, night.StatusCode);
        Assert.Contains("Une entrée de sommeil existe déjà pour cette date.", (await night.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.BadRequest, habit.StatusCode);
        Assert.Contains("Une entrée existe déjà pour cette date.", (await habit.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task MissingDateIsRequired()
    {
        var client = await _factory.CreateUserClientAsync();

        var response = await client.PostAsJsonAsync("/api/sleep-entries", new
        {
            bedTime = "2026-01-14T22:00:00",
            wakeTime = "2026-01-15T06:00:00",
            qualityRating = 5,
            refreshmentRating = 5
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Indiquez la date de la nuit.", (await response.ReadJsonAsync()).ErrorMessages());
    }
}
