namespace Sleeptrack.Dtos
{
    /// <summary>Journée d'habitudes renvoyée par l'API.</summary>
    public class HabitEntryDto
    {
        public string Id { get; set; } = "";
        public DateOnly Date { get; set; }
        public int CaffeineLastTime { get; set; }
        public int AlcoholDrinks { get; set; }
        public int ScreenMinutesBeforeBed { get; set; }
        public int ExerciseMinutes { get; set; }
        public int StressLevel { get; set; }
        public int NapMinutes { get; set; }
        public string? Notes { get; set; }
        public int HabitScore { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
