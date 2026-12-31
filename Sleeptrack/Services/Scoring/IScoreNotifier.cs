namespace Sleeptrack.Services
{
    public record ScoreUpdate(
        string? Date,
        int? TotalScore,
        int? DurationScore,
        int? QualityScore,
        int? RoutineScore,
        string MascotId,
        string MascotKey);

    /// <summary>Contrat de diffusion des scores.</summary>
    public interface IScoreNotifier
    {
        Task ScoreChangedAsync(string userId);
    }

    public sealed class NoScoreNotifier : IScoreNotifier
    {
        public static readonly NoScoreNotifier Instance = new();

        public Task ScoreChangedAsync(string userId) => Task.CompletedTask;
    }
}
