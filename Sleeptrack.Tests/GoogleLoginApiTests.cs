using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests de la connexion avec Google.</summary>
public class GoogleLoginApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public GoogleLoginApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task TheConfigurationGivesTheClientIdToTheBrowser()
    {
        var config = await (await _factory.CreateClient().GetAsync("/api/auth/google/config")).ReadJsonAsync();

        Assert.True(config.GetProperty("enabled").GetBoolean());
        Assert.Equal("client-de-test.apps.googleusercontent.com", config.GetProperty("clientId").GetString());
    }

    [Fact]
    public async Task ANewGoogleAccountGetsTenCreditsAndMustCompleteItsProfileWithConsent()
    {
        var email = Api.NewEmail();
        var response = await GoogleLoginAsync(FakeGoogleTokenValidator.Token("sub-" + email, email));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        var user = body.GetProperty("user");
        Assert.True(user.GetProperty("profileIncomplete").GetBoolean());
        Assert.False(user.GetProperty("hasPassword").GetBoolean());
        Assert.True(user.GetProperty("googleLinked").GetBoolean());

        var client = Authorized(body.GetProperty("token").GetString()!);
        var credits = await (await client.GetAsync("/api/credits")).ReadJsonAsync();
        Assert.Equal(10, credits.GetProperty("balance").GetInt32());

        var withoutConsent = await client.PostAsJsonAsync("/api/users/me/complete-profile", Profile(consent: false));
        Assert.Equal(HttpStatusCode.BadRequest, withoutConsent.StatusCode);

        var completed = await client.PostAsJsonAsync("/api/users/me/complete-profile", Profile(consent: true));
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var me = await (await client.GetAsync("/api/users/me")).ReadJsonAsync();
        Assert.False(me.GetProperty("profileIncomplete").GetBoolean());
        Assert.Equal(7.5m, me.GetProperty("targetSleepHours").GetDecimal());

        var again = await (await GoogleLoginAsync(FakeGoogleTokenValidator.Token("sub-" + email, email))).ReadJsonAsync();
        Assert.Equal(me.GetProperty("id").GetString(), again.GetProperty("user").GetProperty("id").GetString());
        var creditsAgain = await (await Authorized(again.GetProperty("token").GetString()!).GetAsync("/api/credits")).ReadJsonAsync();
        Assert.Equal(10, creditsAgain.GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task AnAccountWithAPasswordIsLinkedByItsVerifiedEmailButNotToASecondGoogleAccount()
    {
        var email = Api.NewEmail();
        var registered = await (await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", Api.Registration(email))).ReadJsonAsync();
        var userId = registered.GetProperty("user").GetProperty("id").GetString();

        var linked = await (await GoogleLoginAsync(FakeGoogleTokenValidator.Token("sub-a", email))).ReadJsonAsync();
        Assert.Equal(userId, linked.GetProperty("user").GetProperty("id").GetString());
        Assert.False(linked.GetProperty("user").GetProperty("profileIncomplete").GetBoolean());
        Assert.True(linked.GetProperty("user").GetProperty("hasPassword").GetBoolean());

        var password = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Api.Password });
        Assert.Equal(HttpStatusCode.OK, password.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GoogleLoginAsync(FakeGoogleTokenValidator.Token("sub-b", email))).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnInvalidTokenOrAnUnverifiedEmailIsRefusedWithoutCreatingAnAccount(bool forged)
    {
        var email = Api.NewEmail();
        var credential = forged ? "pas-un-jeton" : FakeGoogleTokenValidator.Token("sub-" + email, email, emailVerified: false);

        var response = await GoogleLoginAsync(credential);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace((await response.ReadJsonAsync()).GetProperty("title").GetString()));
        var register = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", Api.Registration(email));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
    }

    [Fact]
    public async Task GoogleSignInStillAsksForTheTwoFactorCode()
    {
        var email = Api.NewEmail();
        var registered = await (await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", Api.Registration(email))).ReadJsonAsync();
        var client = Authorized(registered.GetProperty("token").GetString()!);
        var setup = await (await client.PostAsync("/api/users/me/2fa/setup", null)).ReadJsonAsync();
        var secret = setup.GetProperty("sharedKey").GetString()!.Replace(" ", "");
        var enabled = await client.PostAsJsonAsync("/api/users/me/2fa/enable", new { code = Totp.Code(secret, Totp.TimeStep(DateTime.UtcNow)) });
        Assert.Equal(HttpStatusCode.OK, enabled.StatusCode);

        var body = await (await GoogleLoginAsync(FakeGoogleTokenValidator.Token("sub-2fa", email))).ReadJsonAsync();

        Assert.True(body.GetProperty("twoFactorRequired").GetBoolean());
        Assert.Equal("", body.GetProperty("token").GetString());
        Assert.Equal(email.ToLowerInvariant(), body.GetProperty("user").GetProperty("email").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("twoFactorToken").GetString()));
    }

    private Task<HttpResponseMessage> GoogleLoginAsync(string credential) =>
        _factory.CreateClient().PostAsJsonAsync("/api/auth/google", new { credential });

    private HttpClient Authorized(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static object Profile(bool consent) => new
    {
        dateOfBirth = "1999-03-04",
        timeZone = "America/Toronto",
        targetSleepHours = 7.5m,
        goal = "Mieux dormir",
        consent
    };
}
