namespace Sleeptrack.Services
{
    public enum AccountDeletionStatus
    {
        Deleted,
        NotFound,
        InvalidPassword,
        ReportFilesUnavailable,
        Failed
    }

    /// <summary>Contrat de suppression du compte.</summary>
    public interface IAccountService
    {
        Task<AccountDeletionStatus> DeleteAccountAsync(string userId, string currentPassword);
    }
}
