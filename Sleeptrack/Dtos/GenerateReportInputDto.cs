using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>Période d'un nouveau rapport.</summary>
    public class GenerateReportInputDto
    {
        [Required(ErrorMessage = "Reports_StartDate_Required")]
        public DateOnly? StartDate { get; set; }

        [Required(ErrorMessage = "Reports_EndDate_Required")]
        public DateOnly? EndDate { get; set; }
    }
}
