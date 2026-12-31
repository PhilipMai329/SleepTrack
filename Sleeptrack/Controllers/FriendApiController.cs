using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des amis.</summary>
    [Route("api/friends")]
    public class FriendApiController : ApiControllerBase
    {
        private readonly IFriendService _service;

        public FriendApiController(IFriendService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<FriendDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<FriendDto>>> GetFriends([FromQuery] PageQueryDto query)
        {
            return Ok(await _service.GetFriendsPageAsync(CurrentUserId, query));
        }

        [HttpGet("requests")]
        [ProducesResponseType(typeof(PagedResultDto<FriendRequestDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<FriendRequestDto>>> GetRequests([FromQuery] FriendRequestPageQueryDto query)
        {
            return Ok(await _service.GetRequestsPageAsync(CurrentUserId, query));
        }

        [HttpPost("requests")]
        [ProducesResponseType(typeof(MessageDto), StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<MessageDto>> SendRequest(FriendRequestInputDto input)
        {
            var result = await _service.SendRequestAsync(CurrentUserId, input.Email);
            return result.Status switch
            {
                ServiceStatus.Ok => Accepted(new MessageDto { Message = Translate("Friends_RequestSent") }),
                ServiceStatus.NotFound => NotFound(),
                _ => ValidationFailure(result.Errors)
            };
        }

        [HttpPost("requests/{id:length(24)}/accept")]
        [ProducesResponseType(typeof(FriendDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<FriendDto>> Accept(string id)
        {
            return FromResult(await _service.AcceptAsync(id, CurrentUserId));
        }

        [HttpPost("requests/{id:length(24)}/decline")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Decline(string id)
        {
            return await _service.DeclineAsync(id, CurrentUserId) ? NoContent() : NotFound();
        }

        [HttpDelete("{id:length(24)}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Remove(string id)
        {
            return await _service.RemoveAsync(id, CurrentUserId) ? NoContent() : NotFound();
        }
    }
}
