using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes de l'assistant d'aide.</summary>
    [Route("api/assistant")]
    [AllowAnonymous]
    public class AssistantApiController : ApiControllerBase
    {
        private readonly AssistantService _assistant;
        private readonly AssistantQuestionLimiter _limiter;

        public AssistantApiController(AssistantService assistant, AssistantQuestionLimiter limiter)
        {
            _assistant = assistant;
            _limiter = limiter;
        }

        [HttpGet]
        [ProducesResponseType(typeof(AssistantConfigDto), StatusCodes.Status200OK)]
        public ActionResult<AssistantConfigDto> GetConfig()
        {
            return Ok(new AssistantConfigDto { QuestionsPerHour = _limiter.QuestionsPerHour });
        }

        [HttpPost]
        [RequestSizeLimit(4096)]
        [ProducesResponseType(typeof(AssistantAnswerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<AssistantAnswerDto>> Ask(AssistantQuestionDto input, CancellationToken cancellationToken)
        {
            var partition = AssistantQuestionLimiter.PartitionKey(
                User.FindFirstValue(JwtRegisteredClaimNames.Sub), HttpContext.Connection.RemoteIpAddress);
            if (_limiter.TryAcquire(partition) is { } retryAfter)
            {
                Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                var minutes = Math.Max(1, Math.Ceiling(retryAfter.TotalMinutes));
                return Problem(statusCode: StatusCodes.Status429TooManyRequests,
                    title: Translate("Assistant_Limit") + " " + Translate("Assistant_RetryAfter", minutes));
            }

            var answer = await _assistant.AskAsync(input.Question, cancellationToken);
            return answer.Status == AssistantAnswerStatus.Unavailable
                ? TranslatedProblem(StatusCodes.Status503ServiceUnavailable, "Assistant_Unavailable")
                : Ok(answer);
        }
    }
}
