using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Rapport premium.</summary>
    public class Report
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public DateOnly DateRangeStart { get; set; }
        public DateOnly DateRangeEnd { get; set; }

        public string ScoresJson { get; set; } = "";
        public string RecommendationsJson { get; set; } = "";

        [StringLength(500, ErrorMessage = "Report_PdfPath_MaxLength")]
        public string PdfPath { get; set; } = "";

        [StringLength(4000, ErrorMessage = "Report_AiSummaryText_MaxLength")]
        public string? AiSummaryText { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }
    }
}
