using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Mongo;

/// <summary>Tests MongoDB des messages.</summary>
[Collection(MongoDbCollection.Name)]
[Trait("Category", "MongoDB")]
public class MessageRepositoryTests
{
    private readonly MongoDbFixture _mongo;

    public MessageRepositoryTests(MongoDbFixture mongo) => _mongo = mongo;

    [Fact]
    public async Task TheConversationIndexExists()
    {
        var context = _mongo.NewContext();
        await new MessageRepository(context).EnsureIndexesAsync();

        var names = (await (await context.Messages.Indexes.ListAsync()).ToListAsync())
            .Select(index => index["name"].AsString).ToList();

        Assert.Contains("ix_messages_conversation_sent", names);
        Assert.Contains("ix_messages_recipient_read", names);
    }

    [Fact]
    public async Task HistoryIsOneConversationNewestFirst()
    {
        var repository = new MessageRepository(_mongo.NewContext());
        var (alice, bob, carol) = (NewId(), NewId(), NewId());
        var start = new DateTime(2026, 12, 1, 20, 0, 0, DateTimeKind.Utc);
        await repository.AddAsync(MessageFrom(alice, bob, "un", start));
        await repository.AddAsync(MessageFrom(bob, alice, "deux", start.AddMinutes(1)));
        await repository.AddAsync(MessageFrom(alice, bob, "trois", start.AddMinutes(2)));
        await repository.AddAsync(MessageFrom(alice, carol, "autre conversation", start.AddMinutes(3)));

        var page = await repository.GetConversationPageAsync(Message.ConversationKeyFor(bob, alice), new PageRequest(1, 2));

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(new[] { "trois", "deux" }, page.Items.Select(message => message.Text).ToList());
    }

    [Fact]
    public async Task OnlyTheRecipientsMessagesAreMarkedRead()
    {
        var repository = new MessageRepository(_mongo.NewContext());
        var (alice, bob) = (NewId(), NewId());
        await repository.AddAsync(MessageFrom(alice, bob, "un", DateTime.UtcNow));
        await repository.AddAsync(MessageFrom(alice, bob, "deux", DateTime.UtcNow));
        await repository.AddAsync(MessageFrom(bob, alice, "réponse", DateTime.UtcNow));

        Assert.Equal(2, await repository.CountUnreadAsync(bob));
        Assert.Equal(2, await repository.MarkConversationReadAsync(bob, Message.ConversationKeyFor(alice, bob), DateTime.UtcNow));
        Assert.Equal(0, await repository.MarkConversationReadAsync(bob, Message.ConversationKeyFor(alice, bob), DateTime.UtcNow));

        Assert.Equal(0, await repository.CountUnreadAsync(bob));
        Assert.Equal(1, await repository.CountUnreadAsync(alice));
    }

    [Fact]
    public async Task OnlyAcceptedFriendshipsAllowMessages()
    {
        var friendships = new FriendshipRepository(_mongo.NewContext());
        var (alice, bob, carol) = (NewId(), NewId(), NewId());
        var accepted = new Friendship { RequesterId = alice, RecipientId = bob, PairKey = Friendship.PairKeyFor(alice, bob) };
        await friendships.AddAsync(accepted);
        await friendships.AddAsync(new Friendship { RequesterId = carol, RecipientId = alice, PairKey = Friendship.PairKeyFor(carol, alice) });

        Assert.False(await friendships.AreFriendsAsync(alice, bob));
        await friendships.TryAcceptAsync(accepted.Id!, bob, DateTime.UtcNow);

        Assert.True(await friendships.AreFriendsAsync(alice, bob));
        Assert.True(await friendships.AreFriendsAsync(bob, alice));
        Assert.False(await friendships.AreFriendsAsync(alice, carol));
        Assert.False(await friendships.AreFriendsAsync(alice, alice));
    }

    private static Message MessageFrom(string senderId, string recipientId, string text, DateTime sentAt) => new()
    {
        SenderId = senderId,
        RecipientId = recipientId,
        ConversationKey = Message.ConversationKeyFor(senderId, recipientId),
        Text = text,
        SentAt = sentAt
    };

    private static string NewId() => ObjectId.GenerateNewId().ToString();
}
