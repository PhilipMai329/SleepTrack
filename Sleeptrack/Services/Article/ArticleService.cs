using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Gestion des articles.</summary>
    public class ArticleService : CrudService<Article, ArticleDto>, IArticleService
    {
        private readonly IArticleRepository _repository;

        public ArticleService(IArticleRepository repository) : base(repository)
        {
            _repository = repository;
        }

        protected override ArticleDto ToDto(Article model) => model.ToDto();

        protected override Article ToModel(ArticleDto dto) => dto.ToModel();

        protected override void Apply(ArticleDto dto, Article model) => dto.ApplyTo(model);

        protected override void BeforeSave(ArticleDto dto, Article model) => CleanFields(model);

        public static bool IsPublished(ArticleDto article) => article.PublishedAt is null || article.PublishedAt <= DateTime.UtcNow;

        public async Task<PagedResultDto<ArticleDto>> GetPublishedPageAsync(ArticlePageQueryDto query)
        {
            var page = query.ToPageRequest();
            var search = new ArticleSearch(query.Type, query.Title, ArticleVisibility.Published, DateTime.UtcNow, query.Tag);
            return (await _repository.GetPageAsync(search, page)).ToDto(page, ToDto);
        }

        public async Task<PagedResultDto<ArticleDto>> GetAdminPageAsync(AdminArticlePageQueryDto query)
        {
            var page = query.ToPageRequest();
            var search = new ArticleSearch(query.Type, query.Title, query.Status, DateTime.UtcNow);
            return (await _repository.GetPageAsync(search, page)).ToDto(page, ToDto);
        }

        public async Task<ArticleDto?> GetPublishedBySlugAsync(string slug)
        {
            var article = await _repository.GetBySlugAsync(slug);
            if (article is null) return null;
            var dto = ToDto(article);
            return IsPublished(dto) ? dto : null;
        }

        public async Task<ArticleDto> CreateAsync(ArticleDto dto, string authorUserId)
        {
            var article = ToModel(dto);
            article.AuthorUserId = authorUserId;
            CleanFields(article);
            for (var attempt = 0; ; attempt++)
            {
                article.Slug = await GenerateUniqueSlugAsync(article.Title);
                try
                {
                    await _repository.AddAsync(article);
                    return ToDto(article);
                }
                catch (DuplicateKeyException) when (attempt < 3)
                {
                    article.Id = null;
                }
            }
        }

        public static string[] SplitTags(string? tags)
        {
            return (tags ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        }

        private static void CleanFields(Article article)
        {
            article.Title = article.Title.Trim();
            article.Body = article.Body.Trim();
            article.Summary = string.IsNullOrWhiteSpace(article.Summary) ? null : article.Summary.Trim();
            article.CoverImageUrl = string.IsNullOrWhiteSpace(article.CoverImageUrl) ? null : article.CoverImageUrl.Trim();
            article.Tags = string.Join(",", SplitTags(article.Tags).Distinct(StringComparer.OrdinalIgnoreCase));
            article.PublishedAt = DateTime.SpecifyKind(article.PublishedAt, DateTimeKind.Utc);
        }

        private async Task<string> GenerateUniqueSlugAsync(string title)
        {
            var root = SlugFromTitle(title);
            var slug = root;
            var suffix = 2;
            while (await _repository.SlugExistsAsync(slug))
            {
                slug = root + "-" + suffix;
                suffix++;
            }
            return slug;
        }

        public static string SlugFromTitle(string title)
        {
            var text = new StringBuilder();
            foreach (var character in title.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                {
                    text.Append(character);
                }
            }

            var root = Regex.Replace(text.ToString().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            if (root.Length == 0)
            {
                root = "article";
            }
            return root.Length > 180 ? root[..180].TrimEnd('-') : root;
        }
    }
}
