using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat de lecture des données à exporter.</summary>
    public interface IUserDataRepository
    {
        Task<UserDataExport?> GetExportDataAsync(string userId);
    }
}
