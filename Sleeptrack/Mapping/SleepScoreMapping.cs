using System.Text.Json;
using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des scores.</summary>
    public static class SleepScoreMapping
    {
        public static SleepScoreDto ToDto(this SleepScore score, MascotDto mascot) => new()
        {
            Id = score.Id ?? "",
            Date = score.Date,
            DurationScore = score.DurationScore,
            QualityScore = score.QualityScore,
            RoutineScore = score.RoutineScore,
            TotalScore = score.TotalScore,
            HabitScore = score.HabitScore,
            Components = ReadComponents(score.ComponentsJson),
            Mascot = mascot
        };

        private static Dictionary<string, object>? ReadComponents(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, object>>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
