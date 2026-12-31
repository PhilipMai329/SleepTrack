using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Models;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Administration des comptes, transactions et rapports.</summary>
    [Route("api/admin/users")]
    [Authorize(Roles = Roles.Administrateur)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public class AdminUserApiController : ApiControllerBase
    {
        private readonly IAdminUserService _admin;

        public AdminUserApiController(IAdminUserService admin) => _admin = admin;

        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<AdminUserDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<AdminUserDto>>> GetAll([FromQuery] AdminUserPageQueryDto query)
        {
            return Ok(await _admin.GetUsersAsync(CurrentUserId, query));
        }

        [HttpPut("{id:length(24)}/role")]
        [ProducesResponseType(typeof(AdminUserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminUserDto>> UpdateRole(string id, UpdateRoleInputDto input)
        {
            return FromResult(await _admin.ChangeRoleAsync(CurrentUserId, id, input.Role!.Trim()));
        }

        [HttpPut("{id:length(24)}/lock")]
        [ProducesResponseType(typeof(AdminUserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminUserDto>> UpdateLock(string id, UpdateLockInputDto input)
        {
            return FromResult(await _admin.SetLockedAsync(CurrentUserId, id, input.Locked!.Value));
        }

        [HttpGet("~/api/admin/transactions")]
        [ProducesResponseType(typeof(PagedResultDto<AdminTransactionDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<AdminTransactionDto>>> GetTransactions([FromQuery] AdminTransactionPageQueryDto query)
        {
            return Ok(await _admin.GetTransactionsAsync(query));
        }

        [HttpGet("~/api/admin/reports")]
        [ProducesResponseType(typeof(PagedResultDto<AdminReportDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<AdminReportDto>>> GetReports([FromQuery] AdminReportPageQueryDto query)
        {
            return Ok(await _admin.GetReportsAsync(query));
        }
    }
}
