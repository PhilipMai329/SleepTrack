using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de la messagerie.</summary>
    public interface IMessageService
    {
        Task<PagedResultDto<ChatMessageDto>> GetConversationPageAsync(string userId, string friendId, PageQueryDto query);

        Task<ChatMessageDto?> SendAsync(string userId, string friendId, string text);

        Task<long> MarkReadAsync(string userId, string friendId);

        Task<UnreadCountDto> GetUnreadCountAsync(string userId);
    }
}
