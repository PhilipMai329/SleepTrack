using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes de la double authentification.</summary>
    [Route("api/users/me/2fa")]
    public class TwoFactorApiController : ApiControllerBase
    {
        private readonly ITwoFactorService _twoFactor;

        public TwoFactorApiController(ITwoFactorService twoFactor) => _twoFactor = twoFactor;

        [HttpGet]
        [ProducesResponseType(typeof(TwoFactorStatusDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TwoFactorStatusDto>> GetStatus()
        {
            var status = await _twoFactor.GetStatusAsync(CurrentUserId);
            return status == null ? NotFound() : Ok(status);
        }

        [HttpPost("setup")]
        [ProducesResponseType(typeof(TwoFactorSetupDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TwoFactorSetupDto>> Setup()
        {
            return FromResult(await _twoFactor.BeginSetupAsync(CurrentUserId));
        }

        [HttpPost("enable")]
        [ProducesResponseType(typeof(RecoveryCodesDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<RecoveryCodesDto>> Enable(TwoFactorCodeInputDto input)
        {
            return FromResult(await _twoFactor.EnableAsync(CurrentUserId, input.Code));
        }

        [HttpPost("recovery-codes")]
        [ProducesResponseType(typeof(RecoveryCodesDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<RecoveryCodesDto>> RegenerateRecoveryCodes(TwoFactorPasswordInputDto input)
        {
            return FromResult(await _twoFactor.RegenerateRecoveryCodesAsync(CurrentUserId, input.Password));
        }

        [HttpPost("disable")]
        [ProducesResponseType(typeof(TwoFactorStatusDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TwoFactorStatusDto>> Disable(TwoFactorPasswordInputDto input)
        {
            return FromResult(await _twoFactor.DisableAsync(CurrentUserId, input.Password));
        }
    }
}
