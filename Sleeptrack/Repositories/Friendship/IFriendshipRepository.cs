using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux amitiés.</summary>
    public interface IFriendshipRepository : IRepository<Friendship>
    {
        Task<PagedList<Friendship>> GetFriendsPageAsync(string userId, PageRequest page);

        Task<PagedList<Friendship>> GetRequestsPageAsync(string userId, FriendRequestDirection direction, PageRequest page);

        Task<bool> AreFriendsAsync(string userId, string otherUserId);

        Task<bool> TryAcceptAsync(string id, string recipientId, DateTime acceptedAt);

        Task<bool> DeleteReceivedRequestAsync(string id, string recipientId);

        Task<bool> DeleteForParticipantAsync(string id, string userId);
    }
}
