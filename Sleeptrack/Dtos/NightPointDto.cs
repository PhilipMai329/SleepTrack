namespace Sleeptrack.Dtos
{
    /// <summary>Point d'une nuit pour les graphiques.</summary>
    public class NightPointDto
    {
        public DateOnly Date { get; set; }
        public int? TotalScore { get; set; }

        public double SleepHours { get; set; }

        public double BedHour { get; set; }
        public double WakeHour { get; set; }
    }
}
