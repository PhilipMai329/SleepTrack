using System.Text.Json;
using Microsoft.Extensions.Localization;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Rapports premium.</summary>
    public class ReportService : IReportService
    {
        public const int ReportCost = 1;

        private const double LowShare = 0.7;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IReportRepository _reports;
        private readonly ICreditTransactionService _credits;
        private readonly ISleepScoreRepository _scores;
        private readonly IHabitEntryRepository _habitEntries;
        private readonly HabitScoreService _habitScore;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly AiSummaryService _aiSummary;

        public ReportService(IReportRepository reports, ICreditTransactionService credits, ISleepScoreRepository scores,
            IHabitEntryRepository habitEntries, HabitScoreService habitScore, IStringLocalizer<SharedResource> localizer,
            AiSummaryService aiSummary)
        {
            _reports = reports;
            _credits = credits;
            _scores = scores;
            _habitEntries = habitEntries;
            _habitScore = habitScore;
            _localizer = localizer;
            _aiSummary = aiSummary;
        }

        public async Task<PagedResultDto<ReportSummaryDto>> GetPageAsync(string userId, DateRangePageQueryDto query)
        {
            var page = query.ToPageRequest();
            var reports = await _reports.GetPageByUserAsync(userId, query.From, query.To, page);
            return reports.ToDto(page, report => report.ToSummaryDto());
        }

        public async Task<ReportDto?> GetByIdAsync(string id, string userId)
        {
            var report = await _reports.GetByIdAsync(id);
            return report != null && report.UserId == userId ? ToDto(report) : null;
        }

        public async Task<ReportGenerationResult> GenerateAsync(string userId, DateOnly start, DateOnly end, DateOnly today)
        {
            if (start > end || end > today)
            {
                return new ReportGenerationResult(ReportGenerationStatus.InvalidRange);
            }

            if (await _credits.GetBalanceAsync(userId) < ReportCost)
            {
                return new ReportGenerationResult(ReportGenerationStatus.InsufficientCredits);
            }

            var scores = await _scores.GetBetweenDatesAsync(userId, start, end);
            if (scores.Count == 0)
            {
                return new ReportGenerationResult(ReportGenerationStatus.NoData);
            }

            var habits = await _habitEntries.GetBetweenDatesAsync(userId, start, end);
            var content = BuildScores(scores, habits);
            var recommendations = BuildRecommendations(content, habits);

            var report = new Report
            {
                UserId = userId,
                DateRangeStart = start,
                DateRangeEnd = end,
                ScoresJson = JsonSerializer.Serialize(content, JsonOptions),
                RecommendationsJson = JsonSerializer.Serialize(recommendations, JsonOptions),
                AiSummaryText = _aiSummary.FallbackText,
                PdfPath = "",
                CreatedAt = DateTime.UtcNow
            };

            await _reports.AddAsync(report);

            var spend = await _credits.SpendAsync(userId, ReportCost, report.Id);
            if (spend == null)
            {
                await _reports.DeleteAsync(report.Id!);
                return new ReportGenerationResult(ReportGenerationStatus.InsufficientCredits);
            }

            var summary = await _aiSummary.GenerateAsync(content, recommendations);
            if (summary != report.AiSummaryText)
            {
                if (!await _reports.UpdateAiSummaryAsync(report.Id!, userId, summary))
                {
                    throw new InvalidOperationException("Le rapport a disparu avant la sauvegarde du resume.");
                }
                report.AiSummaryText = summary;
                report.PdfPath = "";
            }

            return new ReportGenerationResult(ReportGenerationStatus.Created, ToDto(report));
        }

        private ReportDto ToDto(Report report)
        {
            return new ReportDto
            {
                Id = report.Id ?? "",
                DateRangeStart = report.DateRangeStart,
                DateRangeEnd = report.DateRangeEnd,
                CreatedAt = report.CreatedAt,
                PdfUrl = ReportMapping.PdfUrl(report),
                Scores = ReadScores(report.ScoresJson),
                Recommendations = ReadRecommendations(report.RecommendationsJson)
                    .Select(code =>
                    {
                        var text = _localizer["Reports_Rec_" + code];
                        return new ReportRecommendationDto { Code = code, Text = text.ResourceNotFound ? code : text.Value };
                    })
                    .ToList(),
                AiSummaryText = report.AiSummaryText
            };
        }

        private ReportScoresDto BuildScores(List<SleepScore> scores, List<HabitEntry> habits)
        {
            var best = scores.MaxBy(score => score.TotalScore)!;
            var worst = scores.MinBy(score => score.TotalScore)!;

            var content = new ReportScoresDto
            {
                Nights = scores.Count,
                HabitDays = habits.Count,
                AverageTotal = Moyenne(scores.Select(score => score.TotalScore)),
                AverageDuration = Moyenne(scores.Select(score => score.DurationScore)),
                AverageQuality = Moyenne(scores.Select(score => score.QualityScore)),
                AverageRoutine = Moyenne(scores.Select(score => score.RoutineScore)),
                AverageHabit = habits.Count > 0 ? Moyenne(habits.Select(habit => _habitScore.Calculate(habit))) : null,
                BestNight = best.TotalScore,
                BestNightDate = best.Date.ToString("yyyy-MM-dd"),
                WorstNight = worst.TotalScore,
                WorstNightDate = worst.Date.ToString("yyyy-MM-dd"),
                Daily = scores.Select(score => new ReportNightDto
                {
                    Date = score.Date.ToString("yyyy-MM-dd"),
                    Total = score.TotalScore,
                    Duration = score.DurationScore,
                    Quality = score.QualityScore,
                    Routine = score.RoutineScore
                }).ToList()
            };

            if (scores.Count >= 4)
            {
                int half = scores.Count / 2;
                content.FirstHalfAverage = Moyenne(scores.Take(half).Select(score => score.TotalScore));
                content.SecondHalfAverage = Moyenne(scores.Skip(half).Select(score => score.TotalScore));
            }

            return content;
        }

        private List<string> BuildRecommendations(ReportScoresDto content, List<HabitEntry> habits)
        {
            var codes = new List<string>();

            if (content.AverageDuration < 40 * LowShare) codes.Add("Duration");
            if (content.AverageQuality < 30 * LowShare) codes.Add("Quality");
            if (content.AverageRoutine < 30 * LowShare) codes.Add("Routine");

            if (habits.Count == 0)
            {
                codes.Add("LogHabits");
            }
            else
            {
                double seuil = 20 * LowShare;
                if (habits.Average(habit => _habitScore.CaffeineScore(habit.CaffeineLastTime)) < seuil) codes.Add("Caffeine");
                if (habits.Average(habit => _habitScore.AlcoholScore(habit.AlcoholDrinks)) < seuil) codes.Add("Alcohol");
                if (habits.Average(habit => _habitScore.ScreenScore(habit.ScreenMinutesBeforeBed)) < seuil) codes.Add("Screens");
                if (habits.Average(habit => _habitScore.ExerciseScore(habit.ExerciseMinutes)) < seuil) codes.Add("Exercise");
                if (habits.Average(habit => _habitScore.StressScore(habit.StressLevel)) < seuil) codes.Add("Stress");
            }

            if (content.Trend == ReportTrend.Down) codes.Add("TrendDown");

            if (codes.Count == 0) codes.Add("KeepGoing");

            return codes;
        }

        private static ReportScoresDto? ReadScores(string json)
        {
            try
            {
                var scores = JsonSerializer.Deserialize<ReportScoresDto>(json, JsonOptions);
                return scores is { Nights: > 0 } ? scores : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static List<string> ReadRecommendations(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private static double Moyenne(IEnumerable<int> values)
        {
            return Math.Round(values.Average(), 1);
        }
    }
}
