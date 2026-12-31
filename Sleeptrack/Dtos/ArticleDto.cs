using System.ComponentModel.DataAnnotations;
using Sleeptrack.Models;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO d'un article.</summary>
    public class ArticleDto
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Article_Title_Required")]
        [StringLength(200, ErrorMessage = "Article_Title_MaxLength")]
        public string Title { get; set; } = "";

        [StringLength(200, ErrorMessage = "Article_Slug_MaxLength")]
        public string? Slug { get; set; }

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

        public DateTime? PublishedAt { get; set; }

        public string? AuthorUserId { get; set; }
    }
}
