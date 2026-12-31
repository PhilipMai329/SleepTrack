namespace Sleeptrack.Services
{
    public sealed record UserDataExportDownload(byte[] Content, string ContentType, string FileName);

    /// <summary>Contrat de l'export des données.</summary>
    public interface IUserDataExportService
    {
        Task<UserDataExportDownload?> ExportJsonAsync(string userId);

        Task<UserDataExportDownload?> ExportCsvZipAsync(string userId);
    }
}
