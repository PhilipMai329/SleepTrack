using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Suppression du compte.</summary>
    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _accounts;
        private readonly IReportRepository _reports;
        private readonly IReportFileRepository _reportFiles;
        private readonly ILogger<AccountService> _logger;

        public AccountService(IAccountRepository accounts, IReportRepository reports, IReportFileRepository reportFiles,
            ILogger<AccountService> logger)
        {
            _accounts = accounts;
            _reports = reports;
            _reportFiles = reportFiles;
            _logger = logger;
        }

        public async Task<AccountDeletionStatus> DeleteAccountAsync(string userId, string currentPassword)
        {
            var user = await _accounts.FindByIdAsync(userId);
            if (user == null)
            {
                return AccountDeletionStatus.NotFound;
            }

            if (!PasswordHasher.Verify(currentPassword, user.PasswordHash))
            {
                return AccountDeletionStatus.InvalidPassword;
            }

            try
            {
                foreach (var report in await _reports.GetByUserAsync(userId))
                {
                    if (!string.IsNullOrEmpty(report.Id))
                    {
                        await _reportFiles.DeleteDirectoryAsync(report.Id);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _logger.LogError(exception, "Suppression des rapports PDF impossible pour le compte {UserId}.", userId);
                return AccountDeletionStatus.ReportFilesUnavailable;
            }

            if (!await _accounts.DeleteAsync(userId))
            {
                _logger.LogWarning("Le compte {UserId} n'a pas pu être supprimé.", userId);
                return AccountDeletionStatus.Failed;
            }

            return AccountDeletionStatus.Deleted;
        }
    }
}
