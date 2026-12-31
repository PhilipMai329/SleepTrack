namespace Sleeptrack.Services
{
    public enum ReportEmailStatus
    {
        Sent,
        NotFound,
        NoAddress,
        NotConfigured,
        Failed
    }

    public sealed record ReportEmailResult(ReportEmailStatus Status, string? Recipient = null);

    /// <summary>Contrat d'envoi des rapports par courriel.</summary>
    public interface IReportEmailService
    {
        Task<ReportEmailResult> SendAsync(string reportId, string userId, CancellationToken cancellationToken = default);
    }
}
