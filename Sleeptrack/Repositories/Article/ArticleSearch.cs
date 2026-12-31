namespace Sleeptrack.Repositories
{
    public enum ArticleVisibility
    {
        Published,
        Scheduled
    }

    /// <summary>Critères de recherche des articles.</summary>
    public sealed record ArticleSearch(Models.ArticleType? Type, string? Title, ArticleVisibility? Visibility, DateTime UtcNow,
        string? Tag = null);
}
