using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux messages.</summary>
    public interface IMessageRepository : IRepository<Message>
    {
        Task<PagedList<Message>> GetConversationPageAsync(string conversationKey, PageRequest page);

        Task<long> MarkConversationReadAsync(string recipientId, string conversationKey, DateTime readAt);

        Task<long> CountUnreadAsync(string recipientId);
    }
}
