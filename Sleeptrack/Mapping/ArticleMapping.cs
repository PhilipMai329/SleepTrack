using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des articles.</summary>
    public static class ArticleMapping
    {
        public static ArticleDto ToDto(this Article a) => new()
        {
            Id = a.Id,
            Title = a.Title,
            Slug = a.Slug,
            Type = a.Type,
            Summary = a.Summary,
            Body = a.Body,
            CoverImageUrl = a.CoverImageUrl,
            Tags = a.Tags,
            PublishedAt = a.PublishedAt,
            AuthorUserId = a.AuthorUserId
        };

        public static Article ToModel(this ArticleDto dto) => new()
        {
            Id = null,
            Title = dto.Title,
            Slug = dto.Slug ?? "",
            Type = dto.Type,
            Summary = dto.Summary,
            Body = dto.Body,
            CoverImageUrl = dto.CoverImageUrl,
            Tags = dto.Tags,
            PublishedAt = dto.PublishedAt ?? DateTime.UtcNow,
            AuthorUserId = dto.AuthorUserId
        };

        public static void ApplyTo(this ArticleDto dto, Article a)
        {
            a.Title = dto.Title;
            a.Type = dto.Type;
            a.Summary = dto.Summary;
            a.Body = dto.Body;
            a.CoverImageUrl = dto.CoverImageUrl;
            a.Tags = dto.Tags;
            a.PublishedAt = dto.PublishedAt ?? a.PublishedAt;
        }
    }
}
