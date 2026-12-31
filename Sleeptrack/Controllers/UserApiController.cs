using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes du profil de l'utilisateur connecté.</summary>
    [Route("api/users")]
    public class UserApiController : ApiControllerBase
    {
        private readonly IUserService _users;
        private readonly IUserDataExportService _export;
        private readonly IAccountService _accounts;

        public UserApiController(IUserService users, IUserDataExportService export, IAccountService accounts)
        {
            _users = users;
            _export = export;
            _accounts = accounts;
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserDto>> GetMe()
        {
            var profile = await _users.GetProfileAsync(CurrentUserId);
            return profile == null ? NotFound() : Ok(profile);
        }

        [HttpGet("me/export")]
        [Produces("application/json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Export()
        {
            var download = await _export.ExportJsonAsync(CurrentUserId);
            return download == null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
        }

        [HttpGet("me/export/csv")]
        [Produces("application/zip")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ExportCsv()
        {
            var download = await _export.ExportCsvZipAsync(CurrentUserId);
            return download == null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
        }

        [HttpPost("me/complete-profile")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<UserDto>> CompleteProfile(CompleteProfileInputDto input)
        {
            return FromResult(await _users.CompleteProfileAsync(CurrentUserId, input));
        }

        [HttpPut("me")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<UserDto>> UpdateMe(ProfileInputDto input)
        {
            return FromResult(await _users.UpdateProfileAsync(CurrentUserId, input));
        }

        [HttpPut("me/password")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AuthResponseDto>> ChangePassword(ChangePasswordInputDto input)
        {
            return FromResult(await _users.ChangePasswordAsync(CurrentUserId, input));
        }

        [HttpDelete("me")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteMe([FromBody] DeleteAccountInputDto input)
        {
            return await _accounts.DeleteAccountAsync(CurrentUserId, input.Password) switch
            {
                AccountDeletionStatus.Deleted => NoContent(),
                AccountDeletionStatus.NotFound => NotFound(),
                AccountDeletionStatus.InvalidPassword =>
                    ValidationFailure([new ServiceError(nameof(input.Password), "Account_Delete_InvalidPassword")]),
                AccountDeletionStatus.ReportFilesUnavailable =>
                    TranslatedProblem(StatusCodes.Status500InternalServerError, "Account_Delete_FilesUnavailable"),
                _ => TranslatedProblem(StatusCodes.Status500InternalServerError, "Account_Delete_Error")
            };
        }
    }
}
