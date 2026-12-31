using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Nuit de sommeil.</summary>
    public class SleepEntry
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public DateOnly Date { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime BedTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime WakeTime { get; set; }

        [Range(0, 720, ErrorMessage = "SleepEntry_SleepOnsetMinutes_Range")]
        public int SleepOnsetMinutes { get; set; }

        [Range(0, 50, ErrorMessage = "SleepEntry_Awakenings_Range")]
        public int Awakenings { get; set; }

        [Range(1, 10, ErrorMessage = "SleepEntry_QualityRating_Range")]
        public int QualityRating { get; set; }

        [Range(1, 10, ErrorMessage = "SleepEntry_RefreshmentRating_Range")]
        public int RefreshmentRating { get; set; }

        [StringLength(1000, ErrorMessage = "SleepEntry_Notes_MaxLength")]
        public string? Notes { get; set; }

        [StringLength(4000, ErrorMessage = "SleepEntry_DreamJournal_MaxLength")]
        public string? DreamJournal { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }
    }
}
