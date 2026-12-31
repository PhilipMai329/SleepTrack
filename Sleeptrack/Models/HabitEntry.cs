using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Journée d'habitudes.</summary>
    public class HabitEntry
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public DateOnly Date { get; set; }

        [Range(0, 24, ErrorMessage = "HabitEntry_CaffeineLastTime_Range")]
        public int CaffeineLastTime { get; set; }

        [Range(0, 30, ErrorMessage = "HabitEntry_AlcoholDrinks_Range")]
        public int AlcoholDrinks { get; set; }

        [Range(0, 360, ErrorMessage = "HabitEntry_ScreenMinutesBeforeBed_Range")]
        public int ScreenMinutesBeforeBed { get; set; }

        [Range(0, 480, ErrorMessage = "HabitEntry_ExerciseMinutes_Range")]
        public int ExerciseMinutes { get; set; }

        [Range(1, 10, ErrorMessage = "HabitEntry_StressLevel_Range")]
        public int StressLevel { get; set; }

        [Range(0, 360, ErrorMessage = "HabitEntry_NapMinutes_Range")]
        public int NapMinutes { get; set; }

        [StringLength(1000, ErrorMessage = "HabitEntry_Notes_MaxLength")]
        public string? Notes { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }
    }
}
