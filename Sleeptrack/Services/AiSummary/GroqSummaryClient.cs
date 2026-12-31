using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Sleeptrack.Services
{
    /// <summary>Client Groq du résumé des rapports.</summary>
    public class GroqSummaryClient : IAiSummaryClient
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly HttpClient _http;
        private readonly GroqOptions _options;

        public GroqSummaryClient(HttpClient http, IOptions<GroqOptions> options)
        {
            _http = http;
            _options = options.Value;
            _http.Timeout = TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSeconds, 1, 30));
            _http.MaxResponseContentBufferSize = 64 * 1024;
        }

        public async Task<string?> GenerateAsync(AiSummaryInput input, CancellationToken cancellationToken = default)
        {
            if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey)) return null;

            var body = new
            {
                model = _options.Model,
                max_completion_tokens = 1500,
                reasoning_effort = "low",
                include_reasoning = false,
                messages = new[]
                {
                    new { role = "system", content = """
                    Write a short, supportive SleepTrack report in the language given by language (fr, en or es).
                    Use only the supplied figures, trend and recommendations. Never calculate or invent any score,
                    difference, percentage, quantity or medical conclusion. Do not diagnose or prescribe treatment.
                    All Average*, BestNight, WorstNight, FirstHalfAverage and SecondHalfAverage figures are SCORES
                    expressed in POINTS, never minutes, hours or percentages. AverageDuration is a duration SCORE,
                    not actual sleep time. Call the components duration score, quality score and regularity score.
                    Label each score with points (puntos in Spanish). Do not convert units or use percent symbols.
                    Nights and HabitDays are counts. State the supplied values exactly, without approximation.
                    FirstHalfAverage and SecondHalfAverage describe halves of the REPORT PERIOD, not sleep phases.
                    IMPORTANT: write numbers using placeholders such as {{AverageTotal}}. Do not write any number
                    directly, including in words. Do not write denominators or new quantities. Keep placeholders unchanged.
                    You MUST include ALL of {{AverageTotal}}, {{AverageDuration}}, {{AverageQuality}} and {{AverageRoutine}}.
                    When figures contains AverageHabit, you MUST ALSO include {{AverageHabit}} as the habits score.
                    Otherwise omit AverageHabit. Never omit a mandatory score to shorten the text.
                    Other supplied figures are optional; prefer describing the trend in words to listing them all.
                    Do not use unknown placeholders. Use plain text, no HTML, Markdown, links or headings.
                    Return a JSON object with the property summary, at most four short sentences.
                    """ },
                    new { role = "user", content = JsonSerializer.Serialize(input, JsonOptions) }
                },
                response_format = new
                {
                    type = "json_schema",
                    json_schema = new
                    {
                        name = "sleeptrack_summary",
                        strict = true,
                        schema = new
                        {
                            type = "object",
                            properties = new { summary = new { type = "string" } },
                            required = new[] { "summary" },
                            additionalProperties = false
                        }
                    }
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            request.Content = JsonContent.Create(body);
            using var response = await _http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

            if (!result.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array
                || choices.GetArrayLength() != 1)
            {
                return null;
            }

            var choice = choices[0];
            if (!choice.TryGetProperty("finish_reason", out var reason) || reason.GetString() != "stop") return null;
            var message = choice.GetProperty("message");
            if (message.GetProperty("role").GetString() != "assistant") return null;
            if (message.TryGetProperty("refusal", out var refusal) && refusal.ValueKind != JsonValueKind.Null) return null;
            if (!message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var text = content.GetString();
            if (string.IsNullOrWhiteSpace(text)) return null;
            using var summary = JsonDocument.Parse(text);
            return summary.RootElement.GetProperty("summary").GetString();
        }
    }
}
