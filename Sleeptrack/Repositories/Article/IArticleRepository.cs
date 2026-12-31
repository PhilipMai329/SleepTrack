using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux articles.</summary>
    public interface IArticleRepository : IRepository<Article>
    {
        Task<bool> SlugExistsAsync(string slug);

        Task<Article?> GetBySlugAsync(string slug);

        Task<PagedList<Article>> GetPageAsync(ArticleSearch search, PageRequest page);
    }
}
