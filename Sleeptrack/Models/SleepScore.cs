using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Score de sommeil d'une nuit.</summary>
    public class SleepScore
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public DateOnly Date { get; set; }

        [Range(0, 40, ErrorMessage = "SleepScore_DurationScore_Range")]
        public int DurationScore { get; set; }

        [Range(0, 30, ErrorMessage = "SleepScore_QualityScore_Range")]
        public int QualityScore { get; set; }

        [Range(0, 30, ErrorMessage = "SleepScore_RoutineScore_Range")]
        public int RoutineScore { get; set; }

        [Range(0, 100, ErrorMessage = "SleepScore_TotalScore_Range")]
        public int TotalScore { get; set; }

        public string ComponentsJson { get; set; } = "";

        [Range(0, 100, ErrorMessage = "SleepScore_HabitScore_Range")]
        public int HabitScore { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }
    }
}
