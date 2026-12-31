using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Models;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des articles.</summary>
    [Route("api/articles")]
    public class ArticleApiController : ApiControllerBase
    {
        private readonly IArticleService _service;

        public ArticleApiController(IArticleService service) => _service = service;

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PagedResultDto<ArticleDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<ArticleDto>>> GetAll([FromQuery] ArticlePageQueryDto query)
        {
            return Ok(await _service.GetPublishedPageAsync(query));
        }

        [HttpGet("~/api/admin/articles")]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(PagedResultDto<ArticleDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResultDto<ArticleDto>>> GetAllForAdmin([FromQuery] AdminArticlePageQueryDto query)
        {
            return Ok(await _service.GetAdminPageAsync(query));
        }

        [AllowAnonymous]
        [HttpGet("{id:length(24)}", Name = "GetArticle")]
        public async Task<ActionResult<ArticleDto>> Get(string id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item is null || (!ArticleService.IsPublished(item) && !User.IsInRole(Roles.Administrateur)))
            {
                return NotFound();
            }
            return Ok(item);
        }

        [AllowAnonymous]
        [HttpGet("slug/{slug}")]
        public async Task<ActionResult<ArticleDto>> GetBySlug(string slug)
        {
            var item = await _service.GetPublishedBySlugAsync(slug);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ArticleDto>> Create(ArticleDto dto)
        {
            var created = await _service.CreateAsync(dto, CurrentUserId);
            return CreatedAtRoute("GetArticle", new { id = created.Id }, created);
        }

        [HttpPut("{id:length(24)}")]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Update(string id, ArticleDto dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }

        [HttpDelete("{id:length(24)}")]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Delete(string id)
        {
            var deleted = await _service.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
