namespace Sleeptrack.Dtos
{
    /// <summary>DTO des scores de sommeil.</summary>
    public class SleepScoreDto
    {
        public string Id { get; set; } = "";
        public DateOnly Date { get; set; }
        public int DurationScore { get; set; }
        public int QualityScore { get; set; }
        public int RoutineScore { get; set; }
        public int TotalScore { get; set; }
        public int HabitScore { get; set; }

        public Dictionary<string, object>? Components { get; set; }

        public MascotDto Mascot { get; set; } = new();
    }

    public class LatestScoreDto
    {
        public SleepScoreDto? Score { get; set; }
        public MascotDto Mascot { get; set; } = new();
    }

    public class ScoreSummaryDto
    {
        public SleepScoreDto? LatestScore { get; set; }
        public MascotDto Mascot { get; set; } = new();
        public int? LatestHabitScore { get; set; }
        public DateOnly? LatestHabitDate { get; set; }

        public int PeriodDays { get; set; }
        public int NightsInPeriod { get; set; }
        public int HabitDaysInPeriod { get; set; }
        public double? AverageTotal { get; set; }
        public double? AverageDuration { get; set; }
        public double? AverageQuality { get; set; }
        public double? AverageRoutine { get; set; }
        public double? AverageHabit { get; set; }

        public bool SleepEnteredToday { get; set; }
        public bool HabitsEnteredToday { get; set; }
        public decimal TargetSleepHours { get; set; }
    }
}
