using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux amitiés.</summary>
    public class FriendshipRepository : MongoRepository<Friendship>, IFriendshipRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<Friendship> Filter = Builders<Friendship>.Filter;

        public FriendshipRepository(MongoDbContext context) : base(context.Friendships)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateUniqueIndexAsync(Builders<Friendship>.IndexKeys.Ascending(friendship => friendship.PairKey),
                "ux_friendships_pair");
            await CreateIndexAsync(Builders<Friendship>.IndexKeys.Ascending(friendship => friendship.RequesterId)
                .Ascending(friendship => friendship.Status).Descending(friendship => friendship.CreatedAt),
                "ix_friendships_requester_status_created");
            await CreateIndexAsync(Builders<Friendship>.IndexKeys.Ascending(friendship => friendship.RecipientId)
                .Ascending(friendship => friendship.Status).Descending(friendship => friendship.CreatedAt),
                "ix_friendships_recipient_status_created");
        }

        public Task<PagedList<Friendship>> GetFriendsPageAsync(string userId, PageRequest page)
        {
            var filter = Filter.Eq(friendship => friendship.Status, FriendshipStatus.Accepted) & Participant(userId);
            var sort = Builders<Friendship>.Sort.Descending(friendship => friendship.AcceptedAt)
                .Descending(friendship => friendship.Id);
            return FindPageAsync(filter, sort, page);
        }

        public Task<PagedList<Friendship>> GetRequestsPageAsync(string userId, FriendRequestDirection direction, PageRequest page)
        {
            var side = direction == FriendRequestDirection.Received
                ? Filter.Eq(friendship => friendship.RecipientId, userId)
                : Filter.Eq(friendship => friendship.RequesterId, userId);
            var filter = Filter.Eq(friendship => friendship.Status, FriendshipStatus.Pending) & side;
            var sort = Builders<Friendship>.Sort.Descending(friendship => friendship.CreatedAt)
                .Descending(friendship => friendship.Id);
            return FindPageAsync(filter, sort, page);
        }

        public async Task<bool> AreFriendsAsync(string userId, string otherUserId)
        {
            if (userId == otherUserId)
            {
                return false;
            }

            return await Collection.Find(Filter.Eq(friendship => friendship.PairKey, Friendship.PairKeyFor(userId, otherUserId))
                & Filter.Eq(friendship => friendship.Status, FriendshipStatus.Accepted)).AnyAsync();
        }

        public async Task<bool> TryAcceptAsync(string id, string recipientId, DateTime acceptedAt)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return false;
            }

            var result = await Collection.UpdateOneAsync(
                Filter.Eq(friendship => friendship.Id, id)
                    & Filter.Eq(friendship => friendship.RecipientId, recipientId)
                    & Filter.Eq(friendship => friendship.Status, FriendshipStatus.Pending),
                Builders<Friendship>.Update.Set(friendship => friendship.Status, FriendshipStatus.Accepted)
                    .Set(friendship => friendship.AcceptedAt, acceptedAt));
            return result.ModifiedCount == 1;
        }

        public async Task<bool> DeleteReceivedRequestAsync(string id, string recipientId)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return false;
            }

            var result = await Collection.DeleteOneAsync(
                Filter.Eq(friendship => friendship.Id, id)
                    & Filter.Eq(friendship => friendship.RecipientId, recipientId)
                    & Filter.Eq(friendship => friendship.Status, FriendshipStatus.Pending));
            return result.DeletedCount == 1;
        }

        public async Task<bool> DeleteForParticipantAsync(string id, string userId)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return false;
            }

            var result = await Collection.DeleteOneAsync(Filter.Eq(friendship => friendship.Id, id) & Participant(userId));
            return result.DeletedCount == 1;
        }

        private static FilterDefinition<Friendship> Participant(string userId) =>
            Filter.Eq(friendship => friendship.RequesterId, userId) | Filter.Eq(friendship => friendship.RecipientId, userId);
    }
}
