namespace Sleeptrack.Services
{
    /// <summary>Contrat du fournisseur de résumé IA.</summary>
    public interface IAiSummaryClient
    {
        Task<string?> GenerateAsync(AiSummaryInput input, CancellationToken cancellationToken = default);
    }
}
