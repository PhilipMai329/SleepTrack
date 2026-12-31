namespace Sleeptrack.Repositories
{
    /// <summary>Contrat de stockage des PDF.</summary>
    public interface IReportFileRepository
    {
        Task SaveAsync(string relativePath, byte[] content);
        Task<byte[]?> ReadAsync(string relativePath);

        Task DeleteDirectoryAsync(string relativeDirectory);
    }
}
