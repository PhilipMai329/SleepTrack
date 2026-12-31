using System.ComponentModel.DataAnnotations;
using Sleeptrack.Models;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO de la messagerie.</summary>
    public class ChatMessageInputDto
    {
        [Required(ErrorMessage = "Messages_Text_Required")]
        [StringLength(Message.MaxTextLength, ErrorMessage = "Messages_Text_MaxLength")]
        public string Text { get; set; } = "";
    }

    public class ChatMessageDto
    {
        public string Id { get; set; } = "";
        public string SenderId { get; set; } = "";
        public string RecipientId { get; set; } = "";
        public string Text { get; set; } = "";
        public DateTime SentAt { get; set; }

        public DateTime? ReadAt { get; set; }
    }

    public class UnreadCountDto
    {
        public long Count { get; set; }
    }
}
