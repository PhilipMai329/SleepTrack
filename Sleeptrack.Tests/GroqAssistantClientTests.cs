using Microsoft.Extensions.Options;
using Sleeptrack.Repositories;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests du client Groq de l'assistant.</summary>
public class GroqAssistantClientTests
{
    [Fact]
    public async Task ProviderOnlyReceivesTheQuestionAndDocumentationWithAnAllowlist()
    {
        var handler = new RecordingHandler("stop", "{\"topicIds\":[\"Scores\"]}");
        using var http = new HttpClient(handler);
        var client = new GroqAssistantClient(http, Options.Create(new GroqOptions { Enabled = true, ApiKey = "cle-fictive" }));
        var selected = await client.SelectTopicsAsync("Comment comprendre mon score ?", Topics());
        Assert.Equal(new[] { "Scores" }, selected);
        Assert.Equal("https://api.groq.com/openai/v1/chat/completions", handler.Url);
        using var body = JsonDocument.Parse(handler.Body!);
        var schema = body.RootElement.GetProperty("response_format").GetProperty("json_schema");
        Assert.True(schema.GetProperty("strict").GetBoolean());
        var allowed = schema.GetProperty("schema").GetProperty("properties").GetProperty("topicIds").GetProperty("items").GetProperty("enum");
        Assert.Single(allowed.EnumerateArray());
        Assert.DoesNotContain("UserId", handler.Body!);
        Assert.DoesNotContain("Email", handler.Body!);
        Assert.DoesNotContain("Daily", handler.Body!);
        Assert.False(body.RootElement.GetProperty("include_reasoning").GetBoolean());
    }

    [Theory]
    [InlineData(false, "cle-fictive")]
    [InlineData(true, "")]
    public async Task DisabledOrUnconfiguredClientDoesNotSendRequests(bool enabled, string key)
    {
        var handler = new RecordingHandler("stop", "{}");
        using var http = new HttpClient(handler);
        var client = new GroqAssistantClient(http, Options.Create(new GroqOptions { Enabled = enabled, ApiKey = key }));
        Assert.Null(await client.SelectTopicsAsync("Le score ?", Topics()));
        Assert.Null(handler.Body);
    }

    [Theory]
    [InlineData("length")]
    [InlineData("content_filter")]
    public async Task IncompleteResponsesAreNotAnswers(string reason)
    {
        using var http = new HttpClient(new RecordingHandler(reason, "{\"topicIds\":[\"Scores\"]}"));
        var client = new GroqAssistantClient(http, Options.Create(new GroqOptions { Enabled = true, ApiKey = "cle-fictive" }));
        Assert.Null(await client.SelectTopicsAsync("Le score ?", Topics()));
    }

    private static List<AssistantTopic> Topics() => [new() { Id = "Scores", Title = "Score", Content = "Le score est calculé par le serveur." }];

    private class RecordingHandler : HttpMessageHandler
    {
        private readonly string _reason;
        private readonly string _content;
        public string? Body { get; private set; }
        public string? Url { get; private set; }
        public RecordingHandler(string reason, string content) { _reason = reason; _content = content; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Body = await request.Content!.ReadAsStringAsync(token);
            Url = request.RequestUri!.ToString();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { choices = new[] { new { finish_reason = _reason, message = new { role = "assistant", content = _content } } } })
            };
        }
    }
}
