using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Sleeptrack.Dtos;
using Sleeptrack.Resources;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests du service de résumé IA.</summary>
public class AiSummaryServiceTests : IDisposable
{
    private const string CompleteTemplate = "Total {{AverageTotal}}, durée {{AverageDuration}}, qualité {{AverageQuality}}, régularité {{AverageRoutine}}.";
    private readonly ServiceProvider _provider;
    private readonly FakeAiSummaryClient _client = new();
    private readonly AiSummaryService _service;

    public AiSummaryServiceTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        _provider = services.BuildServiceProvider();
        _service = new AiSummaryService(_client,
            _provider.GetRequiredService<IStringLocalizer<SharedResource>>(), NullLogger<AiSummaryService>.Instance);
    }

    [Theory]
    [InlineData("fr", "72,5", "Total {{AverageTotal}}, durée {{AverageDuration}}, qualité {{AverageQuality}}, régularité {{AverageRoutine}}.")]
    [InlineData("en", "72.5", "Total {{AverageTotal}}, duration {{AverageDuration}}, quality {{AverageQuality}}, routine {{AverageRoutine}}.")]
    [InlineData("es", "72,5", "Total {{AverageTotal}}, duración {{AverageDuration}}, calidad {{AverageQuality}}, regularidad {{AverageRoutine}}.")]
    public async Task ValidSummaryUsesTheRequestedLanguageAndServerFigures(string language, string number, string template)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            _client.Template = template;

            var summary = await _service.GenerateAsync(Scores(), ["Routine"]);

            Assert.Equal(language, _client.LastInput!.Language);
            Assert.Contains(number, summary);
            Assert.DoesNotContain("{{", summary);
            Assert.NotEqual(_service.FallbackText, summary);
            Assert.Equal(72.5, _client.LastInput.Figures["AverageTotal"]);
            Assert.Single(_client.LastInput.Recommendations);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Votre score est 999.")]
    [InlineData(CompleteTemplate + " Une amélioration de 10 %.")]
    [InlineData(CompleteTemplate + " Nombre ajouté : ١٢.")]
    [InlineData("Total {{AverageTotal}} seulement.")]
    [InlineData(CompleteTemplate + " {{UnknownScore}}")]
    [InlineData(CompleteTemplate + " {{AverageHabit}}")]
    [InlineData(CompleteTemplate + " {repère incomplet}")]
    [InlineData(CompleteTemplate + " <script>alerte</script>")]
    public async Task MissingOrIncorrectFiguresUseTheFallback(string? template)
    {
        _client.Template = template;

        Assert.Equal(_service.FallbackText, await _service.GenerateAsync(Scores(), []));
    }

    [Fact]
    public async Task AScoreInPointsIsAccepted()
    {
        _client.Template = CompleteTemplate + " Score de durée : {{AverageDuration}} points.";
        Assert.NotEqual(_service.FallbackText, await _service.GenerateAsync(Scores(), []));
    }

    [Theory]
    [InlineData(" Score : {{AverageTotal}} %.")]
    [InlineData(" Score : {{AverageQuality}} pour cent.")]
    [InlineData(" Score: {{AverageQuality}} percent.")]
    [InlineData(" Puntuación: {{AverageRoutine}} por ciento.")]
    [InlineData(" Durée : {{AverageDuration}} minutes.")]
    [InlineData(" Duration: {{AverageDuration}} hours.")]
    [InlineData(" Duración: {{AverageDuration}} horas.")]
    public async Task ScoresMisrepresentedAsTimeOrPercentagesUseTheFallback(string invalidSentence)
    {
        _client.Template = CompleteTemplate + invalidSentence;
        Assert.Equal(_service.FallbackText, await _service.GenerateAsync(Scores(), []));
    }

    [Fact]
    public async Task AnExcessivelyLongResponseUsesTheFallback()
    {
        _client.Template = CompleteTemplate + new string('a', 4000);
        Assert.Equal(_service.FallbackText, await _service.GenerateAsync(Scores(), []));
    }

    [Fact]
    public async Task AvailableHabitScoreMustBeIncluded()
    {
        var scores = Scores();
        scores.AverageHabit = 66.6;
        _client.Template = CompleteTemplate;
        Assert.Equal(_service.FallbackText, await _service.GenerateAsync(scores, []));

        _client.Template += " Habitudes {{AverageHabit}}.";
        Assert.NotEqual(_service.FallbackText, await _service.GenerateAsync(scores, []));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ApiFailureOrTimeoutDoesNotPreventTheFallback(bool timeout)
    {
        _client.Failure = timeout ? new TaskCanceledException() : new HttpRequestException();
        Assert.Equal(_service.FallbackText, await _service.GenerateAsync(Scores(), []));
    }

    [Fact]
    public async Task InputContainsAggregatesAndNoPersonalDates()
    {
        await _service.GenerateAsync(Scores(), ["Routine"]);
        var input = JsonSerializer.Serialize(_client.LastInput);

        Assert.DoesNotContain("2026-01-15", input);
        Assert.DoesNotContain("Daily", input);
        Assert.DoesNotContain("UserId", input);
        Assert.DoesNotContain("Email", input);
        Assert.DoesNotContain("Goal", input);
        Assert.Equal("Up", _client.LastInput!.Trend);
        Assert.Equal(60, _client.LastInput.Figures["FirstHalfAverage"]);
        Assert.Equal(85, _client.LastInput.Figures["SecondHalfAverage"]);
    }

    private static ReportScoresDto Scores() => new()
    {
        Nights = 8, AverageTotal = 72.5, AverageDuration = 33.2, AverageQuality = 24.3,
        AverageRoutine = 15, BestNight = 90, WorstNight = 55, BestNightDate = "2026-01-15",
        FirstHalfAverage = 60, SecondHalfAverage = 85,
        Daily = [new ReportNightDto { Date = "2026-01-15", Total = 85 }]
    };

    public void Dispose() => _provider.Dispose();
}
