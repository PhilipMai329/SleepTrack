namespace Sleeptrack.Tests;

/// <summary>Tests de l'envoi des rapports par courriel.</summary>
public class ReportEmailApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public ReportEmailApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task TheReportIsSentToTheAccountAddressWithThePdf()
    {
        var email = Api.NewEmail();
        var client = _factory.CreateClient();
        var registered = await (await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email))).ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", registered.GetProperty("token").GetString());
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        var report = await (await client.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" })).ReadJsonAsync();
        var reportId = report.GetProperty("id").GetString();

        var response = await client.SendAsync(HttpMethod.Post, $"/api/reports/{reportId}/email", null, "en");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"The report was sent to {email}.", (await response.ReadJsonAsync()).GetProperty("message").GetString());
        var message = Assert.Single(_factory.Emails.SentTo(email));
        Assert.StartsWith("Your SleepTrack report from", message.Subject);
        var attachment = Assert.Single(message.Attachments!);
        Assert.Equal("application/pdf", attachment.ContentType);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(attachment.Content, 0, 5));
    }

    [Fact]
    public async Task AnotherUsersReportCannotBeSent()
    {
        var owner = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();
        await owner.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        var report = await (await owner.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" })).ReadJsonAsync();
        var before = _factory.Emails.Sent.Count;

        var response = await other.PostAsync($"/api/reports/{report.GetProperty("id").GetString()}/email", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, _factory.Emails.Sent.Count);
    }
}
