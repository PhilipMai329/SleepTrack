using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.JsonWebTokens;
using Sleeptrack.Resources;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Base commune des contrôleurs de l'API.</summary>
    [ApiController]
    [Authorize]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected string CurrentUserId =>
            User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("Le jeton ne contient pas d'identifiant d'utilisateur.");

        private IStringLocalizer<SharedResource> Localizer =>
            HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        protected string Translate(string messageKey, params object[] arguments) => Localizer[messageKey, arguments].Value;

        protected ActionResult ValidationFailure(IEnumerable<ServiceError> errors)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(error.Field, Localizer[error.MessageKey].Value);
            }

            return ValidationProblem(ModelState);
        }

        protected ActionResult TranslatedProblem(int statusCode, string messageKey)
        {
            return Problem(statusCode: statusCode, title: Localizer[messageKey].Value);
        }

        protected ActionResult<T> FromResult<T>(ServiceResult<T> result)
        {
            return result.Status switch
            {
                ServiceStatus.Ok => Ok(result.Value),
                ServiceStatus.NotFound => NotFound(),
                _ => ValidationFailure(result.Errors)
            };
        }
    }
}
