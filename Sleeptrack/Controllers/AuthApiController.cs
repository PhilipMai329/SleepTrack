using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes d'inscription, de connexion et de mot de passe oublié.</summary>
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthApiController : ApiControllerBase
    {
        private readonly IUserService _users;
        private readonly IPasswordResetService _passwordReset;
        private readonly ITwoFactorService _twoFactor;
        private readonly IGoogleTokenValidator _google;

        public AuthApiController(IUserService users, IPasswordResetService passwordReset, ITwoFactorService twoFactor,
            IGoogleTokenValidator google)
        {
            _users = users;
            _passwordReset = passwordReset;
            _twoFactor = twoFactor;
            _google = google;
        }

        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterInputDto input)
        {
            var result = await _users.RegisterAsync(input);
            if (result.Status != ServiceStatus.Ok)
            {
                return ValidationFailure(result.Errors);
            }

            return Created("/api/users/me", result.Value);
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginInputDto input)
        {
            return FromLogin(await _users.LoginAsync(input));
        }

        [HttpPost("login/2fa")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponseDto>> LoginTwoFactor(TwoFactorLoginInputDto input)
        {
            return FromLogin(await _twoFactor.VerifyLoginAsync(input), twoFactorStep: true);
        }

        [HttpGet("google/config")]
        [ProducesResponseType(typeof(GoogleConfigDto), StatusCodes.Status200OK)]
        public ActionResult<GoogleConfigDto> GoogleConfig()
        {
            return Ok(new GoogleConfigDto
            {
                Enabled = _google.IsConfigured,
                ClientId = _google.IsConfigured ? _google.ClientId : null
            });
        }

        [HttpPost("google")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponseDto>> LoginWithGoogle(GoogleLoginInputDto input)
        {
            var result = await _users.LoginWithGoogleAsync(input);
            if (result.Status == LoginStatus.Failed)
            {
                return LoginProblem("Login_Google_Error", "google", true);
            }

            return FromLogin(result);
        }

        private ActionResult<AuthResponseDto> FromLogin(LoginResult result, bool twoFactorStep = false)
        {
            switch (result.Status)
            {
                case LoginStatus.Ok:
                case LoginStatus.TwoFactorRequired:
                    return Ok(result.Response);
                case LoginStatus.Blocked:
                    return LoginProblem("Login_Error_Blocked", "lockedUntil", result.BlockedUntil);
                case LoginStatus.Expired:
                    return LoginProblem("TwoFactor_Error_Expired", "expired", true);
                default:
                    return LoginProblem(twoFactorStep ? "TwoFactor_Error_Code" : "Login_Error_Failed",
                        "remainingAttempts", result.RemainingAttempts);
            }
        }

        private ObjectResult LoginProblem(string messageKey, string extension, object? value)
        {
            var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, StatusCodes.Status401Unauthorized,
                title: Translate(messageKey));
            if (value != null)
            {
                problem.Extensions[extension] = value;
            }

            return new ObjectResult(problem) { StatusCode = StatusCodes.Status401Unauthorized };
        }

        [HttpPost("forgot-password")]
        [ProducesResponseType(typeof(MessageDto), StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<MessageDto>> ForgotPassword(ForgotPasswordInputDto input, CancellationToken cancellationToken)
        {
            await _passwordReset.RequestResetAsync(input.Email, cancellationToken);
            return Accepted(new MessageDto { Message = Translate("ForgotPassword_Sent") });
        }

        [HttpPost("reset-password")]
        [ProducesResponseType(typeof(MessageDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<MessageDto>> ResetPassword(ResetPasswordInputDto input)
        {
            if (!await _passwordReset.ResetPasswordAsync(input.Token, input.NewPassword))
            {
                return ValidationFailure([new ServiceError(nameof(input.Token), "ResetPassword_Error_InvalidLink")]);
            }

            return Ok(new MessageDto { Message = Translate("ResetPassword_Success") });
        }

        [HttpPost("reset-password/check")]
        [ProducesResponseType(typeof(MessageDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<MessageDto>> CheckResetLink(ResetLinkInputDto input)
        {
            var email = await _passwordReset.GetEmailForTokenAsync(input.Token);
            return email == null
                ? ValidationFailure([new ServiceError(nameof(input.Token), "ResetPassword_Error_InvalidLink")])
                : Ok(new MessageDto { Message = email });
        }
    }
}
