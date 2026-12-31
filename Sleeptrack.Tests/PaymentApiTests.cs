using Sleeptrack.Models;

namespace Sleeptrack.Tests;

/// <summary>Tests du paiement.</summary>
public class PaymentApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public PaymentApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CheckoutCreatesAPendingOrderWithoutCredits()
    {
        var client = await _factory.CreateUserClientAsync();

        var response = await client.PostAsync("/api/orders/checkout", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var checkout = await response.ReadJsonAsync();
        var orderId = checkout.GetProperty("orderId").GetString();
        Assert.StartsWith("https://checkout.stripe.test/", checkout.GetProperty("checkoutUrl").GetString());

        var order = await (await client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
        Assert.Equal("Pending", order.GetProperty("status").GetString());
        Assert.Equal(30, order.GetProperty("creditsGranted").GetInt32());
        Assert.Equal(10m, order.GetProperty("amountUsd").GetDecimal());
        Assert.Equal(10, await BalanceAsync(client));
    }

    [Fact]
    public async Task TheCreditPackIsTranslated()
    {
        var client = await _factory.CreateUserClientAsync();

        var pack = await (await client.SendAsync(HttpMethod.Get, "/api/orders/credit-pack", null, "en")).ReadJsonAsync();

        Assert.Equal(30, pack.GetProperty("credits").GetInt32());
        Assert.Equal(10m, pack.GetProperty("priceUsd").GetDecimal());
        Assert.Equal("SleepTrack pack of 30 credits", pack.GetProperty("name").GetString());
    }

    [Fact]
    public async Task AReplayedWebhookDoesNotDoubleTheCredits()
    {
        var client = await _factory.CreateUserClientAsync();
        var orderId = await StartCheckoutAsync(client);
        var webhook = Webhook("paid", orderId);

        Assert.Equal(HttpStatusCode.OK, (await SendWebhookAsync(webhook)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendWebhookAsync(webhook)).StatusCode);
        var concurrent = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SendWebhookAsync(webhook)));
        Assert.All(concurrent, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        Assert.Equal(40, await BalanceAsync(client));
        var credits = await (await client.GetAsync("/api/credits")).ReadJsonAsync();
        var purchase = Assert.Single(credits.GetProperty("transactions").GetProperty("items").EnumerateArray(),
            transaction => transaction.GetProperty("type").GetString() == "Purchase");
        Assert.Equal(30, purchase.GetProperty("amount").GetInt32());
        Assert.Equal(orderId, purchase.GetProperty("referenceId").GetString());
        var order = await (await client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
        Assert.Equal("Paid", order.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CreditsAreNotLostWhenTheFirstAttemptFails()
    {
        var client = await _factory.CreateUserClientAsync();
        var orderId = await StartCheckoutAsync(client);
        var webhook = Webhook("paid", orderId);

        lock (_factory.Store.Gate)
        {
            _factory.Store.FailNextPurchase = true;
        }

        Assert.Equal(HttpStatusCode.InternalServerError, (await SendWebhookAsync(webhook)).StatusCode);

        var pending = await (await client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
        Assert.Equal("Pending", pending.GetProperty("status").GetString());
        Assert.Equal(10, await BalanceAsync(client));

        Assert.Equal(HttpStatusCode.OK, (await SendWebhookAsync(webhook)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendWebhookAsync(webhook)).StatusCode);

        Assert.Equal(40, await BalanceAsync(client));
        var paid = await (await client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
        Assert.Equal("Paid", paid.GetProperty("status").GetString());
    }

    [Fact]
    public async Task AWebhookWithAnInvalidSignatureIsRefused()
    {
        var client = await _factory.CreateUserClientAsync();
        var orderId = await StartCheckoutAsync(client);

        var response = await SendWebhookAsync(Webhook("paid", orderId), signature: "fausse-signature");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(10, await BalanceAsync(client));
    }

    [Fact]
    public async Task AnExpiredSessionMarksTheOrderFailedWithoutCredits()
    {
        var client = await _factory.CreateUserClientAsync();
        var orderId = await StartCheckoutAsync(client);

        Assert.Equal(HttpStatusCode.OK, (await SendWebhookAsync(Webhook("failed", orderId))).StatusCode);

        var order = await (await client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
        Assert.Equal("Failed", order.GetProperty("status").GetString());
        Assert.Equal(10, await BalanceAsync(client));
    }

    [Fact]
    public async Task OnlyTheOwnerCanCancelAPendingOrder()
    {
        var owner = await _factory.CreateUserClientAsync();
        var other = await _factory.CreateUserClientAsync();
        var orderId = await StartCheckoutAsync(owner);

        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"/api/orders/{orderId}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/orders/{orderId}/cancel", null)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await owner.PostAsync($"/api/orders/{orderId}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task APaidOrderCannotBeCancelled()
    {
        var client = await _factory.CreateUserClientAsync();
        var orderId = await StartCheckoutAsync(client);
        await SendWebhookAsync(Webhook("paid", orderId));

        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/api/orders/{orderId}/cancel", null)).StatusCode);
        Assert.Equal(40, await BalanceAsync(client));
    }

    private static async Task<string> StartCheckoutAsync(HttpClient client)
    {
        var response = await client.PostAsync("/api/orders/checkout", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadJsonAsync()).GetProperty("orderId").GetString()!;
    }

    private static string Webhook(string outcome, string orderId) =>
        JsonSerializer.Serialize(new { outcome, sessionId = "cs_test_" + orderId });

    private Task<HttpResponseMessage> SendWebhookAsync(string json, string signature = FakePaymentGateway.ValidSignature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/stripe/webhook")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Stripe-Signature", signature);
        return _factory.CreateClient().SendAsync(request);
    }

    private static async Task<int> BalanceAsync(HttpClient client) =>
        (await (await client.GetAsync("/api/credits")).ReadJsonAsync()).GetProperty("balance").GetInt32();
}
