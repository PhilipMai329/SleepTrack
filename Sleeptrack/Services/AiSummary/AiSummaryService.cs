using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Sleeptrack.Dtos;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Résumé IA des rapports.</summary>
    public class AiSummaryService
    {
        private readonly IAiSummaryClient _client;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly ILogger<AiSummaryService> _logger;

        public AiSummaryService(IAiSummaryClient client, IStringLocalizer<SharedResource> localizer,
            ILogger<AiSummaryService> logger)
        {
            _client = client;
            _localizer = localizer;
            _logger = logger;
        }

        public string FallbackText => _localizer["Reports_AiSummary_Fallback"].Value;

        public async Task<string> GenerateAsync(ReportScoresDto scores, List<string> recommendations)
        {
            try
            {
                var input = BuildInput(scores, recommendations);
                var template = await _client.GenerateAsync(input);
                var summary = ValidateAndFill(template, input.Figures);
                if (summary != null) return summary;
            }
            catch (Exception exception)
            {
                _logger.LogWarning("Resume narratif indisponible ({ErrorType}).", exception.GetType().Name);
            }

            return FallbackText;
        }

        private AiSummaryInput BuildInput(ReportScoresDto scores, List<string> recommendations)
        {
            var figures = new Dictionary<string, double>
            {
                ["AverageTotal"] = scores.AverageTotal,
                ["AverageDuration"] = scores.AverageDuration,
                ["AverageQuality"] = scores.AverageQuality,
                ["AverageRoutine"] = scores.AverageRoutine,
                ["Nights"] = scores.Nights,
                ["HabitDays"] = scores.HabitDays,
                ["BestNight"] = scores.BestNight,
                ["WorstNight"] = scores.WorstNight
            };
            if (scores.AverageHabit.HasValue) figures["AverageHabit"] = scores.AverageHabit.Value;
            if (scores.FirstHalfAverage.HasValue) figures["FirstHalfAverage"] = scores.FirstHalfAverage.Value;
            if (scores.SecondHalfAverage.HasValue) figures["SecondHalfAverage"] = scores.SecondHalfAverage.Value;

            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return new AiSummaryInput
            {
                Language = language is "fr" or "en" or "es" ? language : "fr",
                Figures = figures,
                Trend = scores.Trend.ToString(),
                Recommendations = recommendations.Select(code => _localizer["Reports_Rec_" + code].Value).ToList()
            };
        }

        private static string? ValidateAndFill(string? template, Dictionary<string, double> figures)
        {
            if (string.IsNullOrWhiteSpace(template) || template.Length > 3500) return null;
            if (Regex.IsMatch(template, @"\p{N}") || template.Contains('<') || template.Contains('>')) return null;
            if (Regex.IsMatch(template, @"[%％]|\b(pour\s*cent|percent(age)?|por\s+ciento|porcentaje)\b",
                RegexOptions.IgnoreCase)) return null;

            foreach (var name in figures.Keys)
            {
                if (name is "Nights" or "HabitDays") continue;
                var score = Regex.Escape("{{" + name + "}}");
                var timeUnit = @"\s*(minutes?|mins?|heures?|hours?|horas?|secondes?|seconds?|segundos?)\b";
                if (Regex.IsMatch(template, score + timeUnit, RegexOptions.IgnoreCase)) return null;
            }

            var required = new List<string> { "AverageTotal", "AverageDuration", "AverageQuality", "AverageRoutine" };
            if (figures.ContainsKey("AverageHabit")) required.Add("AverageHabit");
            foreach (var name in required)
            {
                if (!template.Contains("{{" + name + "}}", StringComparison.Ordinal)) return null;
            }

            var matches = Regex.Matches(template, @"\{\{([A-Za-z]+)\}\}");
            foreach (Match match in matches)
            {
                var name = match.Groups[1].Value;
                if (!figures.TryGetValue(name, out var value)) return null;
                template = template.Replace(match.Value, value.ToString("0.#", CultureInfo.CurrentCulture),
                    StringComparison.Ordinal);
            }

            if (template.Contains('{') || template.Contains('}') || template.Length > 4000) return null;
            return template.Trim();
        }
    }
}
