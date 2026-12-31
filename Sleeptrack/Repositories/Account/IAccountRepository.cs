using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat de suppression d'un compte.</summary>
    public interface IAccountRepository
    {
        Task<User?> FindByIdAsync(string userId);

        Task<bool> DeleteAsync(string userId);
    }
}
