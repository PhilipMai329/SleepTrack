using Microsoft.Extensions.DependencyInjection;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests;

/// <summary>Tests des rapports.</summary>
public class ReportApiTests : IClassFixture<SleeptrackApiFactory>
{
    private static readonly object January = new { startDate = "2026-01-01", endDate = "2026-01-31" };

    private readonly SleeptrackApiFactory _factory;

    public ReportApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RegistrationGivesTenWelcomeCredits()
    {
        var client = await _factory.CreateUserClientAsync();

        var credits = await (await client.GetAsync("/api/credits")).ReadJsonAsync();

        Assert.Equal(10, credits.GetProperty("balance").GetInt32());
        var transaction = Assert.Single(credits.GetProperty("transactions").GetProperty("items").EnumerateArray());
        Assert.Equal("FreeGrant", transaction.GetProperty("type").GetString());
        Assert.Equal("Crédits de bienvenue", transaction.GetProperty("typeLabel").GetString());
    }

    [Fact]
    public async Task GeneratingAReportSpendsExactlyOneCredit()
    {
        var client = await _factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate));

        var response = await client.PostAsJsonAsync("/api/reports", January);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var report = await response.ReadJsonAsync();
        var reportId = report.GetProperty("id").GetString();
        Assert.Equal(85, report.GetProperty("scores").GetProperty("averageTotal").GetDouble());
        Assert.Equal(1, report.GetProperty("scores").GetProperty("nights").GetInt32());

        var recommendation = Assert.Single(report.GetProperty("recommendations").EnumerateArray());
        Assert.Equal("Routine", recommendation.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(recommendation.GetProperty("text").GetString()));

        var credits = await (await client.GetAsync("/api/credits")).ReadJsonAsync();
        Assert.Equal(9, credits.GetProperty("balance").GetInt32());
        var spend = Assert.Single(credits.GetProperty("transactions").GetProperty("items").EnumerateArray(),
            transaction => transaction.GetProperty("type").GetString() == "Spend");
        Assert.Equal(-1, spend.GetProperty("amount").GetInt32());
        Assert.Equal(reportId, spend.GetProperty("referenceId").GetString());

        var list = (await (await client.GetAsync("/api/reports")).ReadJsonAsync()).GetProperty("items");
        Assert.Equal(reportId, Assert.Single(list.EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task ReportIsBlockedWhenTheBalanceIsBelowOneCredit()
    {
        var client = await _factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await SpendAllCreditsAsync(await client.GetUserIdAsync());

        var response = await client.PostAsJsonAsync("/api/reports", January);

        Assert.Equal(HttpStatusCode.PaymentRequired, response.StatusCode);
        Assert.Equal(
            "Votre solde est insuffisant : il faut 1 crédit pour générer un rapport. Achetez des crédits pour continuer.",
            (await response.ReadJsonAsync()).GetProperty("title").GetString());
        Assert.Empty((await (await client.GetAsync("/api/reports")).ReadJsonAsync()).GetProperty("items").EnumerateArray());
        Assert.Equal(0, (await (await client.GetAsync("/api/credits")).ReadJsonAsync()).GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task PeriodWithoutScoresOrInvalidPeriodDoesNotSpendACredit()
    {
        var client = await _factory.CreateUserClientAsync();

        var empty = await client.PostAsJsonAsync("/api/reports", January);
        var reversed = await client.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-31", endDate = "2026-01-01" });

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Contains("Aucune nuit n’a de score sur cette période. Aucun crédit n’a été utilisé.",
            (await empty.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
        Assert.Equal(10, (await (await client.GetAsync("/api/credits")).ReadJsonAsync()).GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task PdfIsDownloadableByItsOwnerOnly()
    {
        var owner = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();
        await owner.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        var report = await (await owner.PostAsJsonAsync("/api/reports", January)).ReadJsonAsync();
        var pdfUrl = report.GetProperty("pdfUrl").GetString()!;

        var response = await owner.GetAsync(pdfUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        var content = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(content, 0, 5));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(pdfUrl)).StatusCode);
    }

    private async Task SpendAllCreditsAsync(string userId)
    {
        using var scope = _factory.Services.CreateScope();
        var credits = scope.ServiceProvider.GetRequiredService<ICreditTransactionRepository>();
        var balance = await credits.GetBalanceAsync(userId);
        await credits.AddAsync(userId, CreditTransactionType.Spend, -balance);
    }
}
