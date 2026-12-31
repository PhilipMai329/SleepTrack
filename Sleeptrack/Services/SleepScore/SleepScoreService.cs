using Microsoft.Extensions.Localization;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Lecture des scores et du tableau de bord.</summary>
    public class SleepScoreService : ISleepScoreService
    {
        private static readonly int[] Periods = [7, 30, 90];

        private readonly ISleepScoreRepository _scores;
        private readonly ISleepEntryRepository _sleepEntries;
        private readonly IHabitEntryRepository _habitEntries;
        private readonly IUserRepository _users;
        private readonly HabitScoreService _habitScore;
        private readonly MascotService _mascot;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public SleepScoreService(ISleepScoreRepository scores, ISleepEntryRepository sleepEntries,
            IHabitEntryRepository habitEntries, IUserRepository users, HabitScoreService habitScore,
            MascotService mascot, IStringLocalizer<SharedResource> localizer)
        {
            _scores = scores;
            _sleepEntries = sleepEntries;
            _habitEntries = habitEntries;
            _users = users;
            _habitScore = habitScore;
            _mascot = mascot;
            _localizer = localizer;
        }

        public static int NormalizePeriod(int days)
        {
            return Periods.Contains(days) ? days : 7;
        }

        public async Task<List<SleepScoreDto>> GetByUserAsync(string userId, DateOnly? from, DateOnly? to)
        {
            var scores = from == null && to == null
                ? await _scores.GetByUserAsync(userId)
                : await _scores.GetBetweenDatesAsync(userId, from ?? DateOnly.MinValue, to ?? DateOnly.MaxValue);

            return scores.OrderByDescending(score => score.Date).Select(ToDto).ToList();
        }

        public async Task<SleepScoreDto?> GetByDateAsync(string userId, DateOnly date)
        {
            var score = await _scores.GetByDateAsync(userId, date);
            return score == null ? null : ToDto(score);
        }

        public async Task<LatestScoreDto> GetLatestAsync(string userId)
        {
            var latest = await _scores.GetLatestAsync(userId);
            return new LatestScoreDto
            {
                Score = latest == null ? null : ToDto(latest),
                Mascot = Mascot(latest?.TotalScore)
            };
        }

        public async Task<ScoreSummaryDto> GetSummaryAsync(string userId, int days, DateOnly today)
        {
            days = NormalizePeriod(days);
            var from = today.AddDays(-(days - 1));

            var scores = await _scores.GetBetweenDatesAsync(userId, from, today);
            var habits = await _habitEntries.GetBetweenDatesAsync(userId, from, today);
            var latestHabit = (await _habitEntries.GetByUserAsync(userId)).FirstOrDefault();
            var latestScore = await _scores.GetLatestAsync(userId);
            var user = await _users.GetByIdAsync(userId);

            return new ScoreSummaryDto
            {
                LatestScore = latestScore == null ? null : ToDto(latestScore),
                Mascot = Mascot(latestScore?.TotalScore),
                LatestHabitScore = latestHabit != null ? _habitScore.Calculate(latestHabit) : null,
                LatestHabitDate = latestHabit?.Date,

                PeriodDays = days,
                NightsInPeriod = scores.Count,
                HabitDaysInPeriod = habits.Count,
                AverageTotal = scores.Count > 0 ? scores.Average(s => s.TotalScore) : null,
                AverageDuration = scores.Count > 0 ? scores.Average(s => s.DurationScore) : null,
                AverageQuality = scores.Count > 0 ? scores.Average(s => s.QualityScore) : null,
                AverageRoutine = scores.Count > 0 ? scores.Average(s => s.RoutineScore) : null,
                AverageHabit = habits.Count > 0 ? habits.Average(h => _habitScore.Calculate(h)) : null,

                SleepEnteredToday = await _sleepEntries.ExistsForDateAsync(userId, today),
                HabitsEnteredToday = await _habitEntries.ExistsForDateAsync(userId, today),
                TargetSleepHours = user?.TargetSleepHours ?? 8m
            };
        }

        public async Task<List<NightPointDto>> GetNightsAsync(string userId, int days, DateOnly today)
        {
            days = NormalizePeriod(days);
            var from = today.AddDays(-(days - 1));

            var scores = await _scores.GetBetweenDatesAsync(userId, from, today);
            var nights = await _sleepEntries.GetBetweenDatesAsync(userId, from, today);

            return nights.OrderBy(night => night.Date).Select(night => new NightPointDto
            {
                Date = night.Date,
                TotalScore = scores.FirstOrDefault(s => s.Date == night.Date)?.TotalScore,
                SleepHours = Math.Round(ScoringService.RealSleepMinutes(night) / 60, 2),
                BedHour = DecimalHour(night.BedTime, isBedTime: true),
                WakeHour = DecimalHour(night.WakeTime, isBedTime: false)
            }).ToList();
        }

        private static double DecimalHour(DateTime time, bool isBedTime)
        {
            double hour = time.Hour + time.Minute / 60.0;
            return isBedTime && hour < 12 ? hour + 24 : hour;
        }

        private SleepScoreDto ToDto(SleepScore score) => score.ToDto(Mascot(score.TotalScore));

        private MascotDto Mascot(int? totalScore)
        {
            var state = _mascot.GetState(totalScore);
            return new MascotDto
            {
                Id = state.Id,
                Key = state.Key,
                Label = _localizer[$"Mascot_{state.Key}_Label"].Value,
                Message = _localizer[$"Mascot_{state.Key}_Message"].Value,
                Drawing = new MascotDrawingDto
                {
                    EyeHeight = state.EyeHeight,
                    BagsOpacity = state.BagsOpacity,
                    CheekOpacity = state.CheekOpacity,
                    MouthPath = state.MouthPath,
                    MouthFill = state.MouthFill,
                    HeadOffset = state.HeadOffset,
                    HatX = state.HatX,
                    HatY = state.HatY,
                    HatAngle = state.HatAngle,
                    SmallZOpacity = state.SmallZOpacity,
                    BigZOpacity = state.BigZOpacity,
                    SparkOpacity = state.SparkOpacity
                }
            };
        }
    }
}
