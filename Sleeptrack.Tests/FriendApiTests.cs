namespace Sleeptrack.Tests;

/// <summary>Tests des amis.</summary>
public class FriendApiTests : IClassFixture<SleeptrackApiFactory>
{
    private const string SentMessage = "Si un compte SleepTrack utilise cette adresse, votre demande d’ami lui a été envoyée.";

    private readonly SleeptrackApiFactory _factory;

    public FriendApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task TwoAccountsCanBecomeFriendsThenRemoveEachOther()
    {
        var (alice, aliceEmail) = await RegisterAsync();
        var (bob, bobEmail) = await RegisterAsync();

        var sent = await alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail.ToUpperInvariant() });
        Assert.Equal(HttpStatusCode.Accepted, sent.StatusCode);
        Assert.Equal(SentMessage, (await sent.ReadJsonAsync()).GetProperty("message").GetString());

        var received = await (await bob.GetAsync("/api/friends/requests")).ReadJsonAsync();
        Assert.Equal(1, received.GetProperty("totalCount").GetInt64());
        var request = Assert.Single(received.GetProperty("items").EnumerateArray());
        Assert.Equal(aliceEmail, request.GetProperty("email").GetString());
        Assert.Equal("Received", request.GetProperty("direction").GetString());
        var outgoing = await (await alice.GetAsync("/api/friends/requests?direction=Sent")).ReadJsonAsync();
        Assert.Equal(bobEmail, Assert.Single(outgoing.GetProperty("items").EnumerateArray()).GetProperty("email").GetString());
        Assert.Equal(0, (await (await alice.GetAsync("/api/friends/requests")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());

        var id = request.GetProperty("id").GetString();
        var accepted = await bob.PostAsync($"/api/friends/requests/{id}/accept", null);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(aliceEmail, (await accepted.ReadJsonAsync()).GetProperty("email").GetString());

        var aliceFriends = await (await alice.GetAsync("/api/friends")).ReadJsonAsync();
        Assert.Equal(bobEmail, Assert.Single(aliceFriends.GetProperty("items").EnumerateArray()).GetProperty("email").GetString());
        var bobFriends = await (await bob.GetAsync("/api/friends")).ReadJsonAsync();
        Assert.Equal(aliceEmail, Assert.Single(bobFriends.GetProperty("items").EnumerateArray()).GetProperty("email").GetString());
        Assert.Equal(0, (await (await bob.GetAsync("/api/friends/requests")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"/api/friends/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"/api/friends/{id}")).StatusCode);
        Assert.Equal(0, (await (await bob.GetAsync("/api/friends")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
    }

    [Fact]
    public async Task AnUnknownAddressGetsTheSameAnswerAndCreatesNothing()
    {
        var (alice, _) = await RegisterAsync();
        var (_, bobEmail) = await RegisterAsync();

        var known = await alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail });
        var unknown = await alice.PostAsJsonAsync("/api/friends/requests", new { email = Api.NewEmail() });

        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(known.StatusCode, unknown.StatusCode);
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        var sent = await (await alice.GetAsync("/api/friends/requests?direction=Sent")).ReadJsonAsync();
        Assert.Equal(1, sent.GetProperty("totalCount").GetInt64());
    }

    [Fact]
    public async Task YouCannotAddYourself()
    {
        var (alice, aliceEmail) = await RegisterAsync();

        var response = await alice.PostAsJsonAsync("/api/friends/requests", new { email = aliceEmail.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Vous ne pouvez pas vous ajouter vous-même comme ami.", (await response.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task OnlyTheRecipientCanAcceptOrDecline()
    {
        var (alice, _) = await RegisterAsync();
        var (bob, bobEmail) = await RegisterAsync();
        var (carol, _) = await RegisterAsync();
        await alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail });
        var id = await FirstRequestIdAsync(bob);

        Assert.Equal(HttpStatusCode.NotFound, (await alice.PostAsync($"/api/friends/requests/{id}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsync($"/api/friends/requests/{id}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.PostAsync($"/api/friends/requests/{id}/decline", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.DeleteAsync($"/api/friends/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await bob.PostAsync($"/api/friends/requests/{id}/decline", null)).StatusCode);
        Assert.Equal(0, (await (await bob.GetAsync("/api/friends/requests")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
        Assert.Equal(0, (await (await alice.GetAsync("/api/friends")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PostAsync($"/api/friends/requests/{id}/accept", null)).StatusCode);

        await alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail });
        Assert.Equal(1, (await (await bob.GetAsync("/api/friends/requests")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
    }

    [Fact]
    public async Task ARequestInEitherDirectionIsNeverDuplicated()
    {
        var (alice, aliceEmail) = await RegisterAsync();
        var (bob, bobEmail) = await RegisterAsync();
        var aliceId = await alice.GetUserIdAsync();

        var responses = await Task.WhenAll(
            alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail }),
            alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail }),
            bob.PostAsJsonAsync("/api/friends/requests", new { email = aliceEmail }),
            bob.PostAsJsonAsync("/api/friends/requests", new { email = aliceEmail }));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Accepted, response.StatusCode));
        lock (_factory.Store.Gate)
        {
            Assert.Single(_factory.Store.Friendships, f => f.RequesterId == aliceId || f.RecipientId == aliceId);
        }
    }

    [Fact]
    public async Task TheRequesterCanCancelAPendingRequest()
    {
        var (alice, _) = await RegisterAsync();
        var (bob, bobEmail) = await RegisterAsync();
        await alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail });
        var sent = await (await alice.GetAsync("/api/friends/requests?direction=Sent")).ReadJsonAsync();
        var id = Assert.Single(sent.GetProperty("items").EnumerateArray()).GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"/api/friends/{id}")).StatusCode);

        Assert.Equal(0, (await (await bob.GetAsync("/api/friends/requests")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
    }

    [Fact]
    public async Task FriendsAreListedPageByPage()
    {
        var (alice, aliceEmail) = await RegisterAsync();
        for (var i = 0; i < 3; i++)
        {
            var (friend, _) = await RegisterAsync();
            await friend.PostAsJsonAsync("/api/friends/requests", new { email = aliceEmail });
        }

        var requests = await (await alice.GetAsync("/api/friends/requests?pageSize=100")).ReadJsonAsync();
        foreach (var request in requests.GetProperty("items").EnumerateArray())
        {
            await alice.PostAsync($"/api/friends/requests/{request.GetProperty("id").GetString()}/accept", null);
        }

        var first = await (await alice.GetAsync("/api/friends?page=1&pageSize=2")).ReadJsonAsync();
        var second = await (await alice.GetAsync("/api/friends?page=2&pageSize=2")).ReadJsonAsync();

        Assert.Equal(3, first.GetProperty("totalCount").GetInt64());
        Assert.Equal(2, first.GetProperty("items").GetArrayLength());
        Assert.Equal(1, second.GetProperty("items").GetArrayLength());
        Assert.Equal(2, second.GetProperty("page").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.GetAsync("/api/friends?pageSize=0")).StatusCode);
    }

    [Fact]
    public async Task FriendshipsAreExportedAndDeletedWithTheAccount()
    {
        var (alice, _) = await RegisterAsync();
        var (bob, bobEmail) = await RegisterAsync();
        var aliceId = await alice.GetUserIdAsync();
        await alice.PostAsJsonAsync("/api/friends/requests", new { email = bobEmail });
        await bob.PostAsync($"/api/friends/requests/{await FirstRequestIdAsync(bob)}/accept", null);

        var export = await (await alice.GetAsync("/api/users/me/export")).ReadJsonAsync();
        var exported = Assert.Single(export.GetProperty("friendships").EnumerateArray());
        Assert.Equal(bobEmail, exported.GetProperty("friendEmail").GetString());
        Assert.Equal("Accepted", exported.GetProperty("status").GetString());
        Assert.Equal("Sent", exported.GetProperty("direction").GetString());

        var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me") { Content = JsonContent.Create(new { password = Api.Password }) };
        Assert.Equal(HttpStatusCode.NoContent, (await alice.SendAsync(delete)).StatusCode);

        Assert.Equal(0, (await (await bob.GetAsync("/api/friends")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
        lock (_factory.Store.Gate)
        {
            Assert.DoesNotContain(_factory.Store.Friendships, f => f.RequesterId == aliceId || f.RecipientId == aliceId);
        }
    }

    [Fact]
    public async Task FriendRoutesRequireAToken()
    {
        var anonymous = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/friends")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/friends/requests", new { email = Api.NewEmail() })).StatusCode);
    }

    private async Task<(HttpClient Client, string Email)> RegisterAsync()
    {
        var email = Api.NewEmail();
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await response.ReadJsonAsync()).GetProperty("token").GetString());
        return (client, email);
    }

    private static async Task<string> FirstRequestIdAsync(HttpClient recipient)
    {
        var requests = await (await recipient.GetAsync("/api/friends/requests")).ReadJsonAsync();
        return requests.GetProperty("items")[0].GetProperty("id").GetString()!;
    }
}
