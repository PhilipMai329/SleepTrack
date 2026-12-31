using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes de la messagerie.</summary>
    [Route("api/messages")]
    public class MessageApiController : ApiControllerBase
    {
        private readonly IMessageService _service;

        public MessageApiController(IMessageService service) => _service = service;

        [HttpGet("unread-count")]
        [ProducesResponseType(typeof(UnreadCountDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<UnreadCountDto>> GetUnreadCount()
        {
            return Ok(await _service.GetUnreadCountAsync(CurrentUserId));
        }

        [HttpGet("{friendId:length(24)}")]
        [ProducesResponseType(typeof(PagedResultDto<ChatMessageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<ChatMessageDto>>> GetConversation(string friendId, [FromQuery] PageQueryDto query)
        {
            return Ok(await _service.GetConversationPageAsync(CurrentUserId, friendId, query));
        }

        [HttpPost("{friendId:length(24)}")]
        [ProducesResponseType(typeof(ChatMessageDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ChatMessageDto>> Send(string friendId, ChatMessageInputDto input)
        {
            var message = await _service.SendAsync(CurrentUserId, friendId, input.Text);
            if (message == null)
            {
                return TranslatedProblem(StatusCodes.Status403Forbidden, "Messages_Error_NotFriend");
            }

            return Created($"/api/messages/{friendId}", message);
        }

        [HttpPost("{friendId:length(24)}/read")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> MarkRead(string friendId)
        {
            await _service.MarkReadAsync(CurrentUserId, friendId);
            return NoContent();
        }
    }
}
