namespace Sleeptrack.Models
{
    /// <summary>Export des données d'un utilisateur.</summary>
    public sealed record UserDataExport(
        ExportedProfile Profile,
        IReadOnlyList<ExportedSleepEntry> SleepEntries,
        IReadOnlyList<ExportedHabitEntry> HabitEntries,
        IReadOnlyList<ExportedSleepScore> SleepScores,
        IReadOnlyList<ExportedCreditTransaction> CreditTransactions,
        IReadOnlyList<ExportedOrder> Orders,
        IReadOnlyList<ExportedReport> Reports,
        IReadOnlyList<ExportedArticle> Articles,
        IReadOnlyList<ExportedFriendship> Friendships,
        IReadOnlyList<ExportedMessage> Messages);

    public sealed record ExportedProfile(
        string Email, DateOnly DateOfBirth, string TimeZone, decimal TargetSleepHours, string? Goal, DateTime CreatedAt);

    public sealed record ExportedSleepEntry(
        string Id, DateOnly Date, DateTime BedTime, DateTime WakeTime, int SleepOnsetMinutes, int Awakenings,
        int QualityRating, int RefreshmentRating, string? Notes, string? DreamJournal, DateTime CreatedAt);

    public sealed record ExportedHabitEntry(
        string Id, DateOnly Date, int CaffeineLastTime, int AlcoholDrinks, int ScreenMinutesBeforeBed,
        int ExerciseMinutes, int StressLevel, int NapMinutes, string? Notes, DateTime CreatedAt);

    public sealed record ExportedSleepScore(
        string Id, DateOnly Date, int DurationScore, int QualityScore, int RoutineScore, int TotalScore,
        string ComponentsJson, int HabitScore);

    public sealed record ExportedCreditTransaction(
        string Id, CreditTransactionType Type, int Amount, int Balance, DateTime CreatedAt, string? ReferenceId);

    public sealed record ExportedOrder(
        string Id, decimal AmountUsd, OrderStatus Status, int CreditsGranted, DateTime CreatedAt);

    public sealed record ExportedReport(
        string Id, DateOnly DateRangeStart, DateOnly DateRangeEnd, string ScoresJson, string RecommendationsJson,
        string? AiSummaryText, DateTime CreatedAt);

    public sealed record ExportedArticle(
        string Id, string Title, string Slug, ArticleType Type, string? Summary, string Body,
        string? CoverImageUrl, string? Tags, DateTime PublishedAt);

    public sealed record ExportedFriendship(
        string Id, string FriendEmail, FriendshipStatus Status, FriendRequestDirection Direction,
        DateTime CreatedAt, DateTime? AcceptedAt);

    public sealed record ExportedMessage(
        string Id, string FriendEmail, MessageDirection Direction, string Text, DateTime SentAt, DateTime? ReadAt);
}
