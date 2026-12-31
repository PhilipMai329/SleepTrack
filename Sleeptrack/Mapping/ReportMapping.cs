using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des rapports.</summary>
    public static class ReportMapping
    {
        public static ReportSummaryDto ToSummaryDto(this Report report) => new()
        {
            Id = report.Id ?? "",
            DateRangeStart = report.DateRangeStart,
            DateRangeEnd = report.DateRangeEnd,
            CreatedAt = report.CreatedAt,
            PdfUrl = PdfUrl(report)
        };

        public static string PdfUrl(Report report) => $"/api/reports/{report.Id}/pdf";
    }
}
