using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Sleeptrack.Dtos;

namespace Sleeptrack.Tests;

/// <summary>Tests de la messagerie.</summary>
public class MessageApiTests : IClassFixture<SleeptrackApiFactory>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly SleeptrackApiFactory _factory;

    public MessageApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task TwoFriendsExchangeMessagesInRealTime()
    {
        var alice = await RegisterAsync();
        var bob = await RegisterAsync();
        var carol = await RegisterAsync();
        await MakeFriendsAsync(alice, bob);

        await using var bobTab = await ConnectAsync(bob.Client);
        await using var aliceOtherTab = await ConnectAsync(alice.Client);
        await using var carolTab = await ConnectAsync(carol.Client);
        var bobReceived = Listen(bobTab);
        var aliceEcho = Listen(aliceOtherTab);
        var carolReceived = Listen(carolTab);

        var response = await alice.Client.PostAsJsonAsync($"/api/messages/{bob.Id}", new { text = "  Bonne nuit !  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sent = await response.ReadJsonAsync();
        Assert.Equal("Bonne nuit !", sent.GetProperty("text").GetString());

        var received = await bobReceived.WaitAsync(Timeout);
        Assert.Equal(sent.GetProperty("id").GetString(), received.Id);
        Assert.Equal(alice.Id, received.SenderId);
        Assert.Equal(bob.Id, received.RecipientId);
        Assert.Equal("Bonne nuit !", received.Text);
        Assert.Equal(received.Id, (await aliceEcho.WaitAsync(Timeout)).Id);

        var reply = await bob.Client.PostAsJsonAsync($"/api/messages/{alice.Id}", new { text = "À demain" });
        Assert.Equal(HttpStatusCode.Created, reply.StatusCode);

        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.False(carolReceived.IsCompleted);
    }

    [Fact]
    public async Task ANonFriendGetsForbidden()
    {
        var alice = await RegisterAsync();
        var bob = await RegisterAsync();
        var carol = await RegisterAsync();
        await carol.Client.PostAsJsonAsync("/api/friends/requests", new { email = alice.Email });

        var stranger = await bob.Client.PostAsJsonAsync($"/api/messages/{alice.Id}", new { text = "Salut" });
        var pending = await carol.Client.PostAsJsonAsync($"/api/messages/{alice.Id}", new { text = "Salut" });
        var self = await alice.Client.PostAsJsonAsync($"/api/messages/{alice.Id}", new { text = "Moi" });

        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);
        Assert.Equal("Vous pouvez seulement écrire à vos amis.", (await stranger.ReadJsonAsync()).GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, pending.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        lock (_factory.Store.Gate)
        {
            Assert.DoesNotContain(_factory.Store.Messages, m => m.RecipientId == alice.Id);
        }
    }

    [Theory]
    [InlineData("fr", "Écrivez un message.", "Un message ne peut pas dépasser 1 000 caractères.")]
    [InlineData("en", "Write a message.", "A message cannot be longer than 1,000 characters.")]
    [InlineData("es", "Escribe un mensaje.", "Un mensaje no puede superar los 1000 caracteres.")]
    public async Task AnEmptyOrTooLongTextIsRefusedWithATranslatedMessage(string language, string empty, string tooLong)
    {
        var alice = await RegisterAsync();
        var bob = await RegisterAsync();
        await MakeFriendsAsync(alice, bob);
        var url = $"/api/messages/{bob.Id}";

        var blank = await alice.Client.SendAsync(HttpMethod.Post, url, new { text = "   " }, language);
        var longText = await alice.Client.SendAsync(HttpMethod.Post, url, new { text = new string('a', 1001) }, language);
        var longest = await alice.Client.SendAsync(HttpMethod.Post, url, new { text = new string('a', 1000) }, language);

        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Contains(empty, (await blank.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.BadRequest, longText.StatusCode);
        Assert.Contains(tooLong, (await longText.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.Created, longest.StatusCode);
    }

    [Fact]
    public async Task HistoryIsPagedNewestFirstAndReadingClearsTheUnreadCount()
    {
        var alice = await RegisterAsync();
        var bob = await RegisterAsync();
        await MakeFriendsAsync(alice, bob);
        foreach (var text in new[] { "un", "deux", "trois" })
        {
            await alice.Client.PostAsJsonAsync($"/api/messages/{bob.Id}", new { text });
        }

        await bob.Client.PostAsJsonAsync($"/api/messages/{alice.Id}", new { text = "quatre" });

        Assert.Equal(3, await UnreadAsync(bob.Client));
        Assert.Equal(1, await UnreadAsync(alice.Client));

        var first = await (await bob.Client.GetAsync($"/api/messages/{alice.Id}?pageSize=2")).ReadJsonAsync();
        Assert.Equal(4, first.GetProperty("totalCount").GetInt64());
        var texts = first.GetProperty("items").EnumerateArray().Select(m => m.GetProperty("text").GetString()).ToList();
        Assert.Equal(new[] { "quatre", "trois" }, texts);
        Assert.Equal(4, (await (await alice.Client.GetAsync($"/api/messages/{bob.Id}")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());

        Assert.Equal(HttpStatusCode.NoContent, (await bob.Client.PostAsync($"/api/messages/{alice.Id}/read", null)).StatusCode);

        Assert.Equal(0, await UnreadAsync(bob.Client));
        Assert.Equal(1, await UnreadAsync(alice.Client));
        var history = await (await bob.Client.GetAsync($"/api/messages/{alice.Id}?pageSize=100")).ReadJsonAsync();
        Assert.All(history.GetProperty("items").EnumerateArray().Where(m => m.GetProperty("senderId").GetString() == alice.Id),
            m => Assert.NotEqual(JsonValueKind.Null, m.GetProperty("readAt").ValueKind));
    }

    [Fact]
    public async Task MessagesAreExportedAndDeletedWithTheAccount()
    {
        var alice = await RegisterAsync();
        var bob = await RegisterAsync();
        await MakeFriendsAsync(alice, bob);
        await alice.Client.PostAsJsonAsync($"/api/messages/{bob.Id}", new { text = "Salut Bob" });
        await bob.Client.PostAsJsonAsync($"/api/messages/{alice.Id}", new { text = "Salut Alice" });

        var export = await (await alice.Client.GetAsync("/api/users/me/export")).ReadJsonAsync();
        var messages = export.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(2, messages.Count);
        Assert.Equal("Salut Bob", messages[0].GetProperty("text").GetString());
        Assert.Equal("Sent", messages[0].GetProperty("direction").GetString());
        Assert.Equal("Received", messages[1].GetProperty("direction").GetString());
        Assert.Equal(bob.Email, messages[1].GetProperty("friendEmail").GetString());

        var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me") { Content = JsonContent.Create(new { password = Api.Password }) };
        Assert.Equal(HttpStatusCode.NoContent, (await alice.Client.SendAsync(delete)).StatusCode);

        Assert.Equal(0, (await (await bob.Client.GetAsync($"/api/messages/{alice.Id}")).ReadJsonAsync()).GetProperty("totalCount").GetInt64());
        Assert.Equal(0, await UnreadAsync(bob.Client));
    }

    [Fact]
    public async Task TheChatHubRefusesConnectionsWithoutAValidToken()
    {
        await using var anonymous = BuildConnection(token: null);
        await Assert.ThrowsAnyAsync<Exception>(() => anonymous.StartAsync());

        await using var forged = BuildConnection(token: "pas-un-jeton");
        await Assert.ThrowsAnyAsync<Exception>(() => forged.StartAsync());
    }

    private sealed record Account(HttpClient Client, string Email, string Id);

    private async Task<Account> RegisterAsync()
    {
        var email = Api.NewEmail();
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return new Account(client, email, body.GetProperty("user").GetProperty("id").GetString()!);
    }

    private static async Task MakeFriendsAsync(Account requester, Account recipient)
    {
        await requester.Client.PostAsJsonAsync("/api/friends/requests", new { email = recipient.Email });
        var requests = await (await recipient.Client.GetAsync("/api/friends/requests")).ReadJsonAsync();
        var id = requests.GetProperty("items")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await recipient.Client.PostAsync($"/api/friends/requests/{id}/accept", null)).StatusCode);
    }

    private static async Task<long> UnreadAsync(HttpClient client) =>
        (await (await client.GetAsync("/api/messages/unread-count")).ReadJsonAsync()).GetProperty("count").GetInt64();

    private async Task<HubConnection> ConnectAsync(HttpClient client)
    {
        var connection = BuildConnection(client.DefaultRequestHeaders.Authorization!.Parameter);
        await connection.StartAsync();
        return connection;
    }

    private HubConnection BuildConnection(string? token)
    {
        return new HubConnectionBuilder()
            .WithUrl(new Uri(_factory.Server.BaseAddress, "/hubs/chat"), options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                if (token != null) options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
    }

    private static Task<ChatMessageDto> Listen(HubConnection connection)
    {
        var received = new TaskCompletionSource<ChatMessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<ChatMessageDto>("MessageReceived", message => received.TrySetResult(message));
        return received.Task;
    }
}
