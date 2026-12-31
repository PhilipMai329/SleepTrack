using MongoDB.Bson;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Tests.Mongo;

/// <summary>Tests MongoDB des amitiés.</summary>
[Collection(MongoDbCollection.Name)]
[Trait("Category", "MongoDB")]
public class FriendshipRepositoryTests
{
    private readonly MongoDbFixture _mongo;

    public FriendshipRepositoryTests(MongoDbFixture mongo) => _mongo = mongo;

    [Fact]
    public async Task OnlyOneFriendshipPerPairInEitherDirection()
    {
        var repository = new FriendshipRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var (alice, bob, carol) = (NewId(), NewId(), NewId());

        await repository.AddAsync(Request(alice, bob));

        await Assert.ThrowsAsync<DuplicateKeyException>(() => repository.AddAsync(Request(alice, bob)));
        await Assert.ThrowsAsync<DuplicateKeyException>(() => repository.AddAsync(Request(bob, alice)));
        await repository.AddAsync(Request(alice, carol));
        Assert.Equal(2, (await repository.GetRequestsPageAsync(alice, FriendRequestDirection.Sent, new PageRequest(1, 20))).TotalCount);
    }

    [Fact]
    public async Task SimultaneousCrossedRequestsKeepOnlyOne()
    {
        var repository = new FriendshipRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var (alice, bob) = (NewId(), NewId());

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(async i =>
        {
            try
            {
                await repository.AddAsync(i % 2 == 0 ? Request(alice, bob) : Request(bob, alice));
                return true;
            }
            catch (DuplicateKeyException)
            {
                return false;
            }
        }));

        Assert.Single(results, inserted => inserted);
    }

    [Fact]
    public async Task OnlyTheRecipientCanAcceptAndOnlyOnce()
    {
        var repository = new FriendshipRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var (alice, bob) = (NewId(), NewId());
        var request = Request(alice, bob);
        await repository.AddAsync(request);

        Assert.False(await repository.TryAcceptAsync(request.Id!, alice, DateTime.UtcNow));
        Assert.False(await repository.TryAcceptAsync(request.Id!, NewId(), DateTime.UtcNow));

        var attempts = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => repository.TryAcceptAsync(request.Id!, bob, DateTime.UtcNow)));
        Assert.Single(attempts, accepted => accepted);

        var page = new PageRequest(1, 20);
        Assert.Equal(1, (await repository.GetFriendsPageAsync(alice, page)).TotalCount);
        Assert.Equal(1, (await repository.GetFriendsPageAsync(bob, page)).TotalCount);
        Assert.Equal(0, (await repository.GetRequestsPageAsync(bob, FriendRequestDirection.Received, page)).TotalCount);
        Assert.False(await repository.DeleteReceivedRequestAsync(request.Id!, bob));
    }

    [Fact]
    public async Task OnlyParticipantsCanDeleteAndOnlyTheRecipientCanDecline()
    {
        var repository = new FriendshipRepository(_mongo.NewContext());
        await repository.EnsureIndexesAsync();
        var (alice, bob, carol) = (NewId(), NewId(), NewId());
        var first = Request(alice, bob);
        var second = Request(carol, bob);
        await repository.AddAsync(first);
        await repository.AddAsync(second);

        Assert.False(await repository.DeleteForParticipantAsync(first.Id!, carol));
        Assert.False(await repository.DeleteReceivedRequestAsync(first.Id!, alice));
        Assert.True(await repository.DeleteReceivedRequestAsync(first.Id!, bob));
        Assert.True(await repository.DeleteForParticipantAsync(second.Id!, carol));

        Assert.Null(await repository.GetByIdAsync(first.Id!));
        Assert.Null(await repository.GetByIdAsync(second.Id!));
        Assert.False(await repository.DeleteForParticipantAsync("pas-un-objectid", alice));
    }

    [Fact]
    public async Task EmailsAreReadForTheRequestedAccountsOnly()
    {
        var users = new UserRepository(_mongo.NewContext());
        var alice = new User { Email = "alice@exemple.test" };
        var bob = new User { Email = "bob@exemple.test" };
        await users.AddAsync(alice);
        await users.AddAsync(bob);

        var emails = await users.GetEmailsByIdsAsync([alice.Id!, NewId(), "pas-un-objectid"]);

        Assert.Equal("alice@exemple.test", Assert.Single(emails).Value);
    }

    private static Friendship Request(string requesterId, string recipientId) => new()
    {
        RequesterId = requesterId,
        RecipientId = recipientId,
        PairKey = Friendship.PairKeyFor(requesterId, recipientId),
        Status = FriendshipStatus.Pending
    };

    private static string NewId() => ObjectId.GenerateNewId().ToString();
}
