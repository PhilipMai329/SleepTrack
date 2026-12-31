using System.Text.Json;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Calcul du score de sommeil.</summary>
    public class ScoringService
    {
        private const int JoursRegularite = 14;
        private const int MinimumJoursRegularite = 3;
        private const int RegulariteNeutre = 15;

        private readonly ISleepEntryRepository _sleepEntries;
        private readonly ISleepScoreRepository _sleepScores;
        private readonly IUserRepository _users;
        private readonly IHabitEntryRepository _habitEntries;
        private readonly HabitScoreService _habitScore;
        private readonly IScoreNotifier _notifier;

        public ScoringService(ISleepEntryRepository sleepEntries, ISleepScoreRepository sleepScores,
                              IUserRepository users, IHabitEntryRepository habitEntries,
                              HabitScoreService habitScore, IScoreNotifier? notifier = null)
        {
            _notifier = notifier ?? NoScoreNotifier.Instance;
            _sleepEntries = sleepEntries;
            _sleepScores = sleepScores;
            _users = users;
            _habitEntries = habitEntries;
            _habitScore = habitScore;
        }

        public async Task RecalculateAsync(string userId, DateOnly date)
        {
            await SaveScoreAsync(userId, date);
            await _notifier.ScoreChangedAsync(userId);
        }

        private async Task SaveScoreAsync(string userId, DateOnly date)
        {
            var window = await _sleepEntries.GetBetweenDatesAsync(userId, date.AddDays(-(JoursRegularite - 1)), date);
            var entry = window.FirstOrDefault(e => e.Date == date);
            var existing = await _sleepScores.GetByDateAsync(userId, date);

            if (entry == null)
            {
                if (existing?.Id != null) await _sleepScores.DeleteAsync(existing.Id);
                return;
            }

            var user = await _users.GetByIdAsync(userId);
            if (user == null) return;

            double realMinutes = RealSleepMinutes(entry);
            int duration = DurationScore(realMinutes, user.TargetSleepHours);
            int quality = QualityScore(entry, realMinutes);
            int routine = RoutineScore(window);

            var habitEntry = await _habitEntries.GetByDateAsync(userId, date);
            int habit = habitEntry != null ? _habitScore.Calculate(habitEntry) : 0;

            var score = existing ?? new SleepScore { UserId = userId, Date = date };
            score.DurationScore = duration;
            score.QualityScore = quality;
            score.RoutineScore = routine;
            score.TotalScore = duration + quality + routine;
            score.HabitScore = habit;
            score.ComponentsJson = JsonSerializer.Serialize(new
            {
                dureeReelleMinutes = Arrondir(realMinutes),
                objectifMinutes = Arrondir((double)user.TargetSleepHours * 60),
                duree = duration,
                qualite = quality,
                regularite = routine,
                nuitsRegularite = window.Count,
                historiqueInsuffisant = window.Count < MinimumJoursRegularite,
                habitudes = habit,
                habitudesSaisies = habitEntry != null
            });

            if (existing?.Id != null)
            {
                await _sleepScores.UpdateAsync(existing.Id, score);
                return;
            }

            try
            {
                await _sleepScores.AddAsync(score);
            }
            catch (DuplicateKeyException)
            {
                var current = await _sleepScores.GetByDateAsync(userId, date);
                if (current?.Id != null)
                {
                    score.Id = current.Id;
                    await _sleepScores.UpdateAsync(current.Id, score);
                }
            }
        }

        public static double RealSleepMinutes(SleepEntry entry)
        {
            return (entry.WakeTime - entry.BedTime).TotalMinutes
                   - entry.SleepOnsetMinutes
                   - entry.Awakenings * 5;
        }

        public static int DurationScore(double realMinutes, decimal targetHours)
        {
            double ecart = Math.Abs(realMinutes - (double)targetHours * 60);
            if (ecart <= 15) return 40;
            if (ecart >= 180) return 0;
            return Arrondir(40 * (180 - ecart) / (180 - 15));
        }

        public static int QualityScore(SleepEntry entry, double realMinutes)
        {
            double subjective = entry.QualityRating * 15 / 10.0;
            double timeInBed = (entry.WakeTime - entry.BedTime).TotalMinutes;
            double efficiency = timeInBed > 0 ? Math.Clamp(realMinutes / timeInBed, 0, 1) * 10 : 0;
            double refreshed = entry.RefreshmentRating * 5 / 10.0;
            return Math.Min(30, Arrondir(subjective + efficiency + refreshed));
        }

        public static int RoutineScore(IReadOnlyList<SleepEntry> window)
        {
            if (window.Count < MinimumJoursRegularite) return RegulariteNeutre;

            var bedTimes = window.Select(e => MinutesDepuisMidi(e.BedTime)).ToList();
            var wakeTimes = window.Select(e => e.WakeTime.TimeOfDay.TotalMinutes).ToList();

            double bedScore = Math.Max(0, 15 - EcartType(bedTimes) / 4);
            double wakeScore = Math.Max(0, 15 - EcartType(wakeTimes) / 4);
            return Math.Min(30, Arrondir(bedScore + wakeScore));
        }

        private static double MinutesDepuisMidi(DateTime time)
        {
            return (time.TimeOfDay.TotalMinutes - 720 + 1440) % 1440;
        }

        private static double EcartType(List<double> values)
        {
            double moyenne = values.Average();
            return Math.Sqrt(values.Average(v => (v - moyenne) * (v - moyenne)));
        }

        private static int Arrondir(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
