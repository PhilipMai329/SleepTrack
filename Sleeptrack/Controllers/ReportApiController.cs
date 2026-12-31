using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des rapports premium.</summary>
    [Route("api/reports")]
    public class ReportApiController : ApiControllerBase
    {
        private readonly IReportService _service;
        private readonly ReportPdfService _pdfService;
        private readonly IReportEmailService _emailService;

        public ReportApiController(IReportService service, ReportPdfService pdfService, IReportEmailService emailService)
        {
            _service = service;
            _pdfService = pdfService;
            _emailService = emailService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<ReportSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<ReportSummaryDto>>> GetAll([FromQuery] DateRangePageQueryDto query)
        {
            return Ok(await _service.GetPageAsync(CurrentUserId, query));
        }

        [HttpGet("{id:length(24)}", Name = "GetReport")]
        [ProducesResponseType(typeof(ReportDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ReportDto>> Get(string id)
        {
            var report = await _service.GetByIdAsync(id, CurrentUserId);
            return report == null ? NotFound() : Ok(report);
        }

        [HttpPost]
        [ProducesResponseType(typeof(ReportDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status402PaymentRequired)]
        public async Task<ActionResult<ReportDto>> Create(GenerateReportInputDto input)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var result = await _service.GenerateAsync(CurrentUserId, input.StartDate!.Value, input.EndDate!.Value, today);

            return result.Status switch
            {
                ReportGenerationStatus.Created =>
                    CreatedAtRoute("GetReport", new { id = result.Report!.Id }, result.Report),
                ReportGenerationStatus.InsufficientCredits =>
                    TranslatedProblem(StatusCodes.Status402PaymentRequired, "Reports_NoCredits"),
                ReportGenerationStatus.NoData =>
                    ValidationFailure([new ServiceError(nameof(input.StartDate), "Reports_Error_NoData")]),
                _ =>
                    ValidationFailure([new ServiceError(nameof(input.EndDate), "Reports_Error_InvalidRange")])
            };
        }

        [HttpGet("{id:length(24)}/pdf")]
        [Produces("application/pdf")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPdf(string id)
        {
            var pdf = await _pdfService.GetOrCreateAsync(id, CurrentUserId);
            return pdf is null
                ? NotFound()
                : File(pdf.Content, "application/pdf", pdf.FileName);
        }

        [HttpPost("{id:length(24)}/email")]
        [ProducesResponseType(typeof(MessageDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<MessageDto>> SendByEmail(string id, CancellationToken cancellationToken)
        {
            var result = await _emailService.SendAsync(id, CurrentUserId, cancellationToken);
            return result.Status switch
            {
                ReportEmailStatus.Sent => Ok(new MessageDto { Message = Translate("Reports_Email_Sent", result.Recipient!) }),
                ReportEmailStatus.NotFound => NotFound(),
                ReportEmailStatus.NoAddress => TranslatedProblem(StatusCodes.Status400BadRequest, "Reports_Email_NoAddress"),
                ReportEmailStatus.NotConfigured => TranslatedProblem(StatusCodes.Status503ServiceUnavailable, "Reports_Email_NotConfigured"),
                _ => TranslatedProblem(StatusCodes.Status503ServiceUnavailable, "Reports_Email_Error")
            };
        }
    }
}
