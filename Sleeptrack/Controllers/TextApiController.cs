using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Textes traduits de l'interface.</summary>
    [Route("api/texts")]
    public class TextApiController : ApiControllerBase
    {
        private readonly ITextService _service;

        public TextApiController(ITextService service) => _service = service;

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(TextsDto), StatusCodes.Status200OK)]
        public ActionResult<TextsDto> Get()
        {
            return Ok(_service.GetTexts());
        }
    }
}
