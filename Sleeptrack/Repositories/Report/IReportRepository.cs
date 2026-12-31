using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux rapports.</summary>
    public interface IReportRepository : IRepository<Report>
    {
        Task<bool> UpdatePdfPathAsync(string id, string pdfPath);

        Task<bool> UpdateAiSummaryAsync(string id, string userId, string summary);

        Task<List<Report>> GetByUserAsync(string userId);

        Task<PagedList<Report>> GetPageByUserAsync(string userId, DateOnly? createdFrom, DateOnly? createdTo, PageRequest page);
    }
}
