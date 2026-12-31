using Microsoft.Extensions.DependencyInjection;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests;

/// <summary>Tests du résumé IA dans les rapports.</summary>
public class AiSummaryIntegrationTests
{
    [Theory]
    [InlineData("fr", "Votre score moyen est {{AverageTotal}}, durée {{AverageDuration}}, qualité {{AverageQuality}}, régularité {{AverageRoutine}}.", "Votre score moyen est 85")]
    [InlineData("en", "Your average score is {{AverageTotal}}, duration {{AverageDuration}}, quality {{AverageQuality}}, routine {{AverageRoutine}}.", "Your average score is 85")]
    [InlineData("es", "Tu puntuación media es {{AverageTotal}}, duración {{AverageDuration}}, calidad {{AverageQuality}}, regularidad {{AverageRoutine}}.", "Tu puntuación media es 85")]
    public async Task NewReportPersistsTheSummaryInTheRequestedLanguage(string language, string template, string expected)
    {
        using var factory = new SleeptrackApiFactory();
        factory.AiSummary.Template = template;
        using var client = await factory.CreateUserClientAsync();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        var response = await client.PostAsJsonAsync("/api/reports", Period());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var report = await response.ReadJsonAsync();
        var summary = report.GetProperty("aiSummaryText").GetString();
        Assert.StartsWith(expected, summary);
        Assert.Equal(language, factory.AiSummary.LastInput!.Language);
        Assert.Equal(85, report.GetProperty("scores").GetProperty("averageTotal").GetDouble());

        var saved = await (await client.GetAsync("/api/reports/" + report.GetProperty("id").GetString())).ReadJsonAsync();
        Assert.Equal(summary, saved.GetProperty("aiSummaryText").GetString());
        var pdf = await client.GetAsync(report.GetProperty("pdfUrl").GetString());
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.Equal(9, (await (await client.GetAsync("/api/credits")).ReadJsonAsync()).GetProperty("balance").GetInt32());

        using var other = await factory.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.NotFound,
            (await other.GetAsync("/api/reports/" + report.GetProperty("id").GetString())).StatusCode);
    }

    [Theory]
    [InlineData("unavailable")]
    [InlineData("wrong-number")]
    [InlineData("timeout")]
    public async Task AiFailureStillCreatesAReportWithFallbackAndOneCreditSpent(string failure)
    {
        using var factory = new SleeptrackApiFactory();
        if (failure == "wrong-number") factory.AiSummary.Template = "Votre score est 999.";
        if (failure == "timeout") factory.AiSummary.Failure = new TaskCanceledException();
        using var client = await factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        var response = await client.PostAsJsonAsync("/api/reports", Period());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var report = await response.ReadJsonAsync();
        Assert.Contains("indisponible", report.GetProperty("aiSummaryText").GetString());
        Assert.DoesNotContain("999", report.GetProperty("aiSummaryText").GetString());
        Assert.Equal(85, report.GetProperty("scores").GetProperty("averageTotal").GetDouble());
        Assert.Equal(9, (await (await client.GetAsync("/api/credits")).ReadJsonAsync()).GetProperty("balance").GetInt32());
        Assert.Single(factory.Store.Reports);
    }

    [Fact]
    public async Task RejectedReportsDoNotCallTheAi()
    {
        using var factory = new SleeptrackApiFactory();
        using var client = await factory.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/reports", Period())).StatusCode);

        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ICreditTransactionRepository>()
            .AddAsync(await client.GetUserIdAsync(), CreditTransactionType.Spend, -10);
        Assert.Equal(HttpStatusCode.PaymentRequired, (await client.PostAsJsonAsync("/api/reports", Period())).StatusCode);
        Assert.Equal(0, factory.AiSummary.Calls);
    }

    private static object Period() => new { startDate = "2026-01-01", endDate = "2026-01-31" };
}
