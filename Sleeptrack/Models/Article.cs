using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Article de conseils.</summary>
    public class Article
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [Required(ErrorMessage = "Article_Title_Required")]
        [StringLength(200, ErrorMessage = "Article_Title_MaxLength")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Article_Slug_Required")]
        [StringLength(200, ErrorMessage = "Article_Slug_MaxLength")]
        public string Slug { get; set; } = "";

        [BsonRepresentation(BsonType.String)]
        public ArticleType Type { get; set; }

        [StringLength(500, ErrorMessage = "Article_Summary_MaxLength")]
        public string? Summary { get; set; }

        [Required(ErrorMessage = "Article_Body_Required")]
        [StringLength(4000, ErrorMessage = "Article_Body_MaxLength")]
        public string Body { get; set; } = "";

        [Url(ErrorMessage = "Article_CoverImageUrl_Url")]
        [StringLength(500, ErrorMessage = "Article_CoverImageUrl_MaxLength")]
        public string? CoverImageUrl { get; set; }

        [StringLength(300, ErrorMessage = "Article_Tags_MaxLength")]
        public string? Tags { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PublishedAt { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? AuthorUserId { get; set; }
    }
}
