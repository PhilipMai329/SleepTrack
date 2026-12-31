using System.Text.Json.Serialization;

namespace Sleeptrack.Dtos
{
    [JsonConverter(typeof(JsonStringEnumConverter<ReportTrend>))]
    public enum ReportTrend
    {
        None,
        Up,
        Down,
        Stable
    }

    /// <summary>Scores et tendance d'un rapport.</summary>
    public class ReportScoresDto
    {
        public const double TrendThreshold = 5;

        public int Nights { get; set; }
        public int HabitDays { get; set; }

        public double AverageTotal { get; set; }
        public double AverageDuration { get; set; }
        public double AverageQuality { get; set; }
        public double AverageRoutine { get; set; }
        public double? AverageHabit { get; set; }

        public int BestNight { get; set; }
        public string? BestNightDate { get; set; }
        public int WorstNight { get; set; }
        public string? WorstNightDate { get; set; }

        public double? FirstHalfAverage { get; set; }
        public double? SecondHalfAverage { get; set; }

        public List<ReportNightDto> Daily { get; set; } = [];

        public ReportTrend Trend
        {
            get
            {
                if (FirstHalfAverage == null || SecondHalfAverage == null)
                {
                    return ReportTrend.None;
                }

                double change = SecondHalfAverage.Value - FirstHalfAverage.Value;
                if (change >= TrendThreshold) return ReportTrend.Up;
                if (change <= -TrendThreshold) return ReportTrend.Down;
                return ReportTrend.Stable;
            }
        }
    }

    public class ReportNightDto
    {
        public string Date { get; set; } = "";
        public int Total { get; set; }
        public int Duration { get; set; }
        public int Quality { get; set; }
        public int Routine { get; set; }
    }
}
