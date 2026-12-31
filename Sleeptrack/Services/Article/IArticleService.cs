using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion des articles.</summary>
    public interface IArticleService : ICrudService<ArticleDto>
    {
        Task<PagedResultDto<ArticleDto>> GetPublishedPageAsync(ArticlePageQueryDto query);

        Task<PagedResultDto<ArticleDto>> GetAdminPageAsync(AdminArticlePageQueryDto query);

        Task<ArticleDto?> GetPublishedBySlugAsync(string slug);

        Task<ArticleDto> CreateAsync(ArticleDto dto, string authorUserId);
    }
}
