using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>Nuit envoyée à l'API.</summary>
    public class SleepEntryInputDto
    {
        [Required(ErrorMessage = "SleepEntry_Date_Required")]
        public DateOnly? Date { get; set; }

        [Required(ErrorMessage = "SleepEntry_BedTime_Required")]
        public DateTime? BedTime { get; set; }

        [Required(ErrorMessage = "SleepEntry_WakeTime_Required")]
        public DateTime? WakeTime { get; set; }

        [Range(0, 720, ErrorMessage = "SleepEntry_SleepOnsetMinutes_Range")]
        public int SleepOnsetMinutes { get; set; }

        [Range(0, 50, ErrorMessage = "SleepEntry_Awakenings_Range")]
        public int Awakenings { get; set; }

        [Range(1, 10, ErrorMessage = "SleepEntry_QualityRating_Range")]
        public int QualityRating { get; set; }

        [Range(1, 10, ErrorMessage = "SleepEntry_RefreshmentRating_Range")]
        public int RefreshmentRating { get; set; }

        [StringLength(1000, ErrorMessage = "SleepEntry_Notes_MaxLength")]
        public string? Notes { get; set; }

        [StringLength(4000, ErrorMessage = "SleepEntry_DreamJournal_MaxLength")]
        public string? DreamJournal { get; set; }
    }
}
