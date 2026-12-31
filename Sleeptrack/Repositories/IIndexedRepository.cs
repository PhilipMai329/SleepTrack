namespace Sleeptrack.Repositories
{
    /// <summary>Repository qui crée ses index.</summary>
    public interface IIndexedRepository
    {
        Task EnsureIndexesAsync();
    }
}
