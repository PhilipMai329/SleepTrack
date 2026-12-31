namespace Sleeptrack.Dtos
{
    /// <summary>Nuit renvoyée par l'API.</summary>
    public class SleepEntryDto
    {
        public string Id { get; set; } = "";
        public DateOnly Date { get; set; }
        public DateTime BedTime { get; set; }
        public DateTime WakeTime { get; set; }
        public int SleepOnsetMinutes { get; set; }
        public int Awakenings { get; set; }
        public int QualityRating { get; set; }
        public int RefreshmentRating { get; set; }
        public string? Notes { get; set; }
        public string? DreamJournal { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
