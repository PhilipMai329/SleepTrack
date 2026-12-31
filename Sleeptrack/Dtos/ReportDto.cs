namespace Sleeptrack.Dtos
{
    public class ReportSummaryDto
    {
        public string Id { get; set; } = "";
        public DateOnly DateRangeStart { get; set; }
        public DateOnly DateRangeEnd { get; set; }
        public DateTime CreatedAt { get; set; }
        public string PdfUrl { get; set; } = "";
    }

    /// <summary>DTO des rapports.</summary>
    public class ReportDto : ReportSummaryDto
    {
        public ReportScoresDto? Scores { get; set; }

        public List<ReportRecommendationDto> Recommendations { get; set; } = [];

        public string? AiSummaryText { get; set; }
    }

    public class ReportRecommendationDto
    {
        public string Code { get; set; } = "";
        public string Text { get; set; } = "";
    }
}
