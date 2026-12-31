using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux articles.</summary>
    public class ArticleRepository : MongoRepository<Article>, IArticleRepository, IIndexedRepository
    {
        public ArticleRepository(MongoDbContext context) : base(context.Articles)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateUniqueIndexAsync(Builders<Article>.IndexKeys.Ascending(article => article.Slug), "ux_articles_slug");
            await CreateIndexAsync(Builders<Article>.IndexKeys.Descending(article => article.PublishedAt), "ix_articles_published");
            await CreateIndexAsync(Builders<Article>.IndexKeys.Ascending(article => article.Type).Descending(article => article.PublishedAt),
                "ix_articles_type_published");
        }

        public async Task<bool> SlugExistsAsync(string slug)
        {
            return await Collection.Find(Builders<Article>.Filter.Eq(article => article.Slug, slug)).AnyAsync();
        }

        public async Task<Article?> GetBySlugAsync(string slug)
        {
            return await Collection.Find(Builders<Article>.Filter.Eq(article => article.Slug, slug)).FirstOrDefaultAsync();
        }

        public Task<PagedList<Article>> GetPageAsync(ArticleSearch search, PageRequest page)
        {
            var filter = Builders<Article>.Filter.Empty;
            if (search.Type != null)
            {
                filter &= Builders<Article>.Filter.Eq(article => article.Type, search.Type.Value);
            }
            if (!string.IsNullOrWhiteSpace(search.Title))
            {
                filter &= Builders<Article>.Filter.Regex(article => article.Title, MongoPaging.Contains(search.Title));
            }
            if (!string.IsNullOrWhiteSpace(search.Tag))
            {
                filter &= Builders<Article>.Filter.Regex(article => article.Tags, MongoPaging.ListItem(search.Tag));
            }
            if (search.Visibility == ArticleVisibility.Published)
            {
                filter &= Builders<Article>.Filter.Lte(article => article.PublishedAt, search.UtcNow);
            }
            else if (search.Visibility == ArticleVisibility.Scheduled)
            {
                filter &= Builders<Article>.Filter.Gt(article => article.PublishedAt, search.UtcNow);
            }

            return FindPageAsync(filter, Builders<Article>.Sort.Descending(article => article.PublishedAt), page);
        }
    }
}
