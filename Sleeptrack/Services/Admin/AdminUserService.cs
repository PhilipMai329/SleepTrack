using Microsoft.Extensions.Localization;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Administration des comptes.</summary>
    public class AdminUserService : IAdminUserService
    {
        private readonly IAdminUserRepository _repository;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AdminUserService(IAdminUserRepository repository, IStringLocalizer<SharedResource> localizer)
        {
            _repository = repository;
            _localizer = localizer;
        }

        public async Task<PagedResultDto<AdminUserDto>> GetUsersAsync(string currentUserId, AdminUserPageQueryDto query)
        {
            var now = DateTime.UtcNow;
            var page = query.ToPageRequest();
            var users = await _repository.GetUsersPageAsync(new UserSearch(query.Email, query.Role, query.Locked, now), page);

            var ids = UserIds(users.Items.Select(user => user.Id));
            var balances = await _repository.GetBalancesAsync(ids);
            var reportCounts = await _repository.GetReportCountsAsync(ids);

            return users.ToDto(page, user =>
            {
                var dto = user.ToAdminDto(RoleLabel(user.Role), now);
                dto.IsCurrentUser = dto.Id == currentUserId;
                dto.CreditBalance = balances.GetValueOrDefault(dto.Id);
                dto.ReportCount = reportCounts.GetValueOrDefault(dto.Id);
                return dto;
            });
        }

        public async Task<ServiceResult<AdminUserDto>> ChangeRoleAsync(string currentUserId, string userId, string role)
        {
            if (!Roles.IsValid(role))
            {
                return ServiceResult<AdminUserDto>.Invalid(nameof(UpdateRoleInputDto.Role), "Admin_Role_Invalid");
            }

            if (userId == currentUserId)
            {
                return ServiceResult<AdminUserDto>.Invalid(nameof(UpdateRoleInputDto.Role), "Admin_Role_Self");
            }

            var user = await _repository.FindByIdAsync(userId);
            if (user == null || !await _repository.SetRoleAsync(userId, role))
            {
                return ServiceResult<AdminUserDto>.NotFound();
            }

            user.Role = role;
            return ServiceResult<AdminUserDto>.Ok(user.ToAdminDto(RoleLabel(role), DateTime.UtcNow));
        }

        public async Task<ServiceResult<AdminUserDto>> SetLockedAsync(string currentUserId, string userId, bool locked)
        {
            if (userId == currentUserId)
            {
                return ServiceResult<AdminUserDto>.Invalid(nameof(UpdateLockInputDto.Locked), "Admin_Lock_Self");
            }

            DateTime? lockoutEnd = locked ? DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc) : null;
            var user = await _repository.FindByIdAsync(userId);
            if (user == null || !await _repository.SetLockoutEndAsync(userId, lockoutEnd))
            {
                return ServiceResult<AdminUserDto>.NotFound();
            }

            user.LockoutEnd = lockoutEnd;
            return ServiceResult<AdminUserDto>.Ok(user.ToAdminDto(RoleLabel(user.Role), DateTime.UtcNow));
        }

        public async Task<PagedResultDto<AdminTransactionDto>> GetTransactionsAsync(AdminTransactionPageQueryDto query)
        {
            var page = query.ToPageRequest();
            var transactions = await _repository.GetTransactionsPageAsync(query.UserId, query.Type, query.From, query.To, page);
            var emails = await _repository.GetEmailsAsync(UserIds(transactions.Items.Select(transaction => transaction.UserId)));
            return transactions.ToDto(page, transaction => new AdminTransactionDto
            {
                Id = transaction.Id ?? "",
                UserId = transaction.UserId ?? "",
                UserEmail = emails.GetValueOrDefault(transaction.UserId ?? "", ""),
                Type = transaction.Type,
                TypeLabel = _localizer[$"Credits_Type_{transaction.Type}"].Value,
                Amount = transaction.Amount,
                Balance = transaction.Balance,
                CreatedAt = transaction.CreatedAt
            });
        }

        public async Task<PagedResultDto<AdminReportDto>> GetReportsAsync(AdminReportPageQueryDto query)
        {
            var page = query.ToPageRequest();
            var reports = await _repository.GetReportsPageAsync(query.UserId, query.From, query.To, page);
            var emails = await _repository.GetEmailsAsync(UserIds(reports.Items.Select(report => report.UserId)));
            return reports.ToDto(page, report => new AdminReportDto
            {
                Id = report.Id ?? "",
                UserId = report.UserId ?? "",
                UserEmail = emails.GetValueOrDefault(report.UserId ?? "", ""),
                DateRangeStart = report.DateRangeStart,
                DateRangeEnd = report.DateRangeEnd,
                HasPdf = !string.IsNullOrEmpty(report.PdfPath),
                CreatedAt = report.CreatedAt
            });
        }

        private static List<string> UserIds(IEnumerable<string?> ids) =>
            ids.Where(id => !string.IsNullOrEmpty(id)).Select(id => id!).Distinct().ToList();

        private string RoleLabel(string role)
        {
            var label = _localizer[$"Role_{role}"];
            return label.ResourceNotFound ? role : label.Value;
        }
    }
}
