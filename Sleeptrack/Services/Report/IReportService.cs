using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    public enum ReportGenerationStatus
    {
        Created,
        InvalidRange,
        NoData,
        InsufficientCredits
    }

    public sealed record ReportGenerationResult(ReportGenerationStatus Status, ReportDto? Report = null);

    /// <summary>Contrat des rapports premium.</summary>
    public interface IReportService
    {
        Task<PagedResultDto<ReportSummaryDto>> GetPageAsync(string userId, DateRangePageQueryDto query);

        Task<ReportDto?> GetByIdAsync(string id, string userId);

        Task<ReportGenerationResult> GenerateAsync(string userId, DateOnly start, DateOnly end, DateOnly today);
    }
}
