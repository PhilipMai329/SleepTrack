using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de l'administration des comptes.</summary>
    public interface IAdminUserService
    {
        Task<PagedResultDto<AdminUserDto>> GetUsersAsync(string currentUserId, AdminUserPageQueryDto query);

        Task<ServiceResult<AdminUserDto>> ChangeRoleAsync(string currentUserId, string userId, string role);

        Task<ServiceResult<AdminUserDto>> SetLockedAsync(string currentUserId, string userId, bool locked);

        Task<PagedResultDto<AdminTransactionDto>> GetTransactionsAsync(AdminTransactionPageQueryDto query);

        Task<PagedResultDto<AdminReportDto>> GetReportsAsync(AdminReportPageQueryDto query);
    }
}
