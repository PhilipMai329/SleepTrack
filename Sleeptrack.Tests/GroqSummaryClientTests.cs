using Microsoft.Extensions.Options;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests du client Groq des résumés.</summary>
public class GroqSummaryClientTests
{
    [Fact]
    public async Task RequestUsesGroqWithStrictJsonAndOnlyAggregateInput()
    {
        var handler = new RecordingHandler(Response("Un résumé avec {{AverageTotal}}."));
        using var http = new HttpClient(handler);
        var client = Client(http);

        var result = await client.GenerateAsync(Input());

        Assert.Equal("Un résumé avec {{AverageTotal}}.", result);
        Assert.Equal("https://api.groq.com/openai/v1/chat/completions", handler.Url);
        Assert.Equal("Bearer", handler.Authorization!.Scheme);
        Assert.Equal("cle-fictive-pour-tests", handler.Authorization.Parameter);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal("openai/gpt-oss-120b", body.RootElement.GetProperty("model").GetString());
        Assert.Equal(1500, body.RootElement.GetProperty("max_completion_tokens").GetInt32());
        Assert.Equal("low", body.RootElement.GetProperty("reasoning_effort").GetString());
        Assert.False(body.RootElement.GetProperty("include_reasoning").GetBoolean());
        var format = body.RootElement.GetProperty("response_format");
        Assert.True(format.GetProperty("json_schema").GetProperty("strict").GetBoolean());
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        var messages = body.RootElement.GetProperty("messages");
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        using var input = JsonDocument.Parse(messages[1].GetProperty("content").GetString()!);
        Assert.Equal("fr", input.RootElement.GetProperty("language").GetString());
        Assert.Equal(85, input.RootElement.GetProperty("figures").GetProperty("AverageTotal").GetDouble());
    }

    [Theory]
    [InlineData(false, "cle-fictive-pour-tests")]
    [InlineData(true, "")]
    public async Task DisabledClientOrMissingKeyNeverSendsARequest(bool enabled, string key)
    {
        var handler = new RecordingHandler(Response("texte"));
        using var http = new HttpClient(handler);
        var client = new GroqSummaryClient(http, Options.Create(new GroqOptions { Enabled = enabled, ApiKey = key }));

        Assert.Null(await client.GenerateAsync(Input()));
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData("length", false)]
    [InlineData("content_filter", false)]
    [InlineData("stop", true)]
    [InlineData("tool_calls", false)]
    public async Task IncompleteResponsesAndRefusalsAreNotUsed(string finishReason, bool refused)
    {
        var handler = new RecordingHandler(Response("texte", finishReason, refused));
        using var http = new HttpClient(handler);
        Assert.Null(await Client(http).GenerateAsync(Input()));
    }

    [Theory]
    [InlineData("{\"choices\":[]}")]
    [InlineData("{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"role\":\"assistant\",\"content\":null}}]}")]
    public async Task EmptyResponsesAreNotUsed(string response)
    {
        using var http = new HttpClient(new RecordingHandler(response));
        Assert.Null(await Client(http).GenerateAsync(Input()));
    }

    [Fact]
    public async Task InvalidJsonIsReportedToTheSummaryService()
    {
        using var http = new HttpClient(new RecordingHandler("not-json"));
        await Assert.ThrowsAsync<JsonException>(() => Client(http).GenerateAsync(Input()));
    }

    [Theory]
    [InlineData(401)]
    [InlineData(429)]
    [InlineData(503)]
    public async Task HttpErrorsAreReportedToTheSummaryService(int status)
    {
        var handler = new RecordingHandler("{}", (HttpStatusCode)status);
        using var http = new HttpClient(handler);
        await Assert.ThrowsAsync<HttpRequestException>(() => Client(http).GenerateAsync(Input()));
    }

    [Fact]
    public async Task TimeoutCancelsAStalledRequest()
    {
        using var http = new HttpClient(new StalledHandler());
        var client = new GroqSummaryClient(http, Options.Create(new GroqOptions
        {
            Enabled = true, ApiKey = "cle-fictive-pour-tests", TimeoutSeconds = 1
        }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GenerateAsync(Input()));
    }

    private static GroqSummaryClient Client(HttpClient http) => new(http, Options.Create(new GroqOptions
    {
        Enabled = true, ApiKey = "cle-fictive-pour-tests"
    }));

    private static AiSummaryInput Input() => new()
    {
        Language = "fr", Figures = new() { ["AverageTotal"] = 85 }, Recommendations = ["Une routine régulière."]
    };

    private static string Response(string summary, string finishReason = "stop", bool refused = false) =>
        JsonSerializer.Serialize(new
        {
            choices = new[] { new
            {
                finish_reason = finishReason,
                message = new
                {
                    role = "assistant", content = JsonSerializer.Serialize(new { summary }),
                    refusal = refused ? "refused" : null
                }
            } }
        });

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly string _response;
        private readonly HttpStatusCode _status;
        public int Calls { get; private set; }
        public string? Url { get; private set; }
        public string? Body { get; private set; }
        public AuthenticationHeaderValue? Authorization { get; private set; }

        public RecordingHandler(string response, HttpStatusCode status = HttpStatusCode.OK)
        {
            _response = response;
            _status = status;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            Url = request.RequestUri!.ToString();
            Authorization = request.Headers.Authorization;
            Body = await request.Content!.ReadAsStringAsync(token);
            return new HttpResponseMessage(_status) { Content = new StringContent(_response) };
        }
    }

    private sealed class StalledHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException("Le delai du client aurait du annuler la requete.");
        }
    }
}
