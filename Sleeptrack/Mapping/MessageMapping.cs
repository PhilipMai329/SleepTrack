using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des messages.</summary>
    public static class MessageMapping
    {
        public static ChatMessageDto ToDto(this Message message) => new()
        {
            Id = message.Id ?? "",
            SenderId = message.SenderId,
            RecipientId = message.RecipientId,
            Text = message.Text,
            SentAt = message.SentAt,
            ReadAt = message.ReadAt
        };
    }
}
