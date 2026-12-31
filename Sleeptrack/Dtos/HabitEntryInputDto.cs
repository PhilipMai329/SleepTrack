using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>Journée d'habitudes envoyée à l'API.</summary>
    public class HabitEntryInputDto
    {
        [Required(ErrorMessage = "HabitEntry_Date_Required")]
        public DateOnly? Date { get; set; }

        [Range(0, 24, ErrorMessage = "HabitEntry_CaffeineLastTime_Range")]
        public int CaffeineLastTime { get; set; }

        [Range(0, 30, ErrorMessage = "HabitEntry_AlcoholDrinks_Range")]
        public int AlcoholDrinks { get; set; }

        [Range(0, 360, ErrorMessage = "HabitEntry_ScreenMinutesBeforeBed_Range")]
        public int ScreenMinutesBeforeBed { get; set; }

        [Range(0, 480, ErrorMessage = "HabitEntry_ExerciseMinutes_Range")]
        public int ExerciseMinutes { get; set; }

        [Range(1, 10, ErrorMessage = "HabitEntry_StressLevel_Range")]
        public int StressLevel { get; set; }

        [Range(0, 360, ErrorMessage = "HabitEntry_NapMinutes_Range")]
        public int NapMinutes { get; set; }

        [StringLength(1000, ErrorMessage = "HabitEntry_Notes_MaxLength")]
        public string? Notes { get; set; }
    }
}
