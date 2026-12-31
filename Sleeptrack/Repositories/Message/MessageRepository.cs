using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès aux messages.</summary>
    public class MessageRepository : MongoRepository<Message>, IMessageRepository, IIndexedRepository
    {
        private static readonly FilterDefinitionBuilder<Message> Filter = Builders<Message>.Filter;

        public MessageRepository(MongoDbContext context) : base(context.Messages)
        {
        }

        public async Task EnsureIndexesAsync()
        {
            await CreateIndexAsync(Builders<Message>.IndexKeys.Ascending(message => message.ConversationKey)
                .Descending(message => message.SentAt), "ix_messages_conversation_sent");
            await CreateIndexAsync(Builders<Message>.IndexKeys.Ascending(message => message.RecipientId)
                .Ascending(message => message.ReadAt), "ix_messages_recipient_read");
        }

        public Task<PagedList<Message>> GetConversationPageAsync(string conversationKey, PageRequest page)
        {
            var sort = Builders<Message>.Sort.Descending(message => message.SentAt).Descending(message => message.Id);
            return FindPageAsync(Filter.Eq(message => message.ConversationKey, conversationKey), sort, page);
        }

        public async Task<long> MarkConversationReadAsync(string recipientId, string conversationKey, DateTime readAt)
        {
            var result = await Collection.UpdateManyAsync(
                Filter.Eq(message => message.ConversationKey, conversationKey)
                    & Filter.Eq(message => message.RecipientId, recipientId)
                    & Filter.Eq(message => message.ReadAt, null),
                Builders<Message>.Update.Set(message => message.ReadAt, readAt));
            return result.ModifiedCount;
        }

        public Task<long> CountUnreadAsync(string recipientId)
        {
            return Collection.CountDocumentsAsync(
                Filter.Eq(message => message.RecipientId, recipientId) & Filter.Eq(message => message.ReadAt, null));
        }
    }
}
