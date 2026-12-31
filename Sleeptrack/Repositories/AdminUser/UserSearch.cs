namespace Sleeptrack.Repositories
{
    /// <summary>Critères de recherche des comptes.</summary>
    public sealed record UserSearch(string? Email, string? Role, bool? Locked, DateTime UtcNow);
}
