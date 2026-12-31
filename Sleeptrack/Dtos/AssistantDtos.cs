using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO de l'assistant d'aide.</summary>
    public class AssistantQuestionDto
    {
        public const int MaximumLength = 600;

        [Required(ErrorMessage = "Assistant_QuestionRequired")]
        [StringLength(MaximumLength, MinimumLength = 3, ErrorMessage = "Assistant_QuestionLength")]
        public string Question { get; set; } = "";
    }

    public enum AssistantAnswerStatus
    {
        Answered,
        OutOfScope,
        Unavailable
    }

    public class AssistantAnswerDto
    {
        public string Answer { get; set; } = "";
        public AssistantAnswerStatus Status { get; set; } = AssistantAnswerStatus.Answered;
        public List<string> Sources { get; set; } = [];
    }

    public class AssistantConfigDto
    {
        public int MaximumLength { get; set; } = AssistantQuestionDto.MaximumLength;
        public int QuestionsPerHour { get; set; }
    }
}
