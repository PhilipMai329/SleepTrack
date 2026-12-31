using System.IO.Compression;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests de la double authentification.</summary>
public class TwoFactorApiTests : IClassFixture<SleeptrackApiFactory>
{
    private readonly SleeptrackApiFactory _factory;

    public TwoFactorApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task FiveWrongPasswordsBlockTheLoginAndANewPasswordLiftsTheBlock()
    {
        var email = Api.NewEmail();
        var session = await RegisterAsync(email);

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var wrong = await LoginAsync(email, "mauvais-mot-de-passe");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            Assert.Equal(5 - attempt, (await wrong.ReadJsonAsync()).GetProperty("remainingAttempts").GetInt32());
        }

        var fifth = await LoginAsync(email, "mauvais-mot-de-passe");
        Assert.Equal(HttpStatusCode.Unauthorized, fifth.StatusCode);
        var lockedUntil = (await fifth.ReadJsonAsync()).GetProperty("lockedUntil").GetDateTime();
        Assert.InRange(lockedUntil, DateTime.UtcNow.AddMinutes(4), DateTime.UtcNow.AddMinutes(6));

        var blocked = await LoginAsync(email, Api.Password);
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);
        Assert.True((await blocked.ReadJsonAsync()).TryGetProperty("lockedUntil", out _));
        Assert.Equal(HttpStatusCode.OK, (await session.GetAsync("/api/users/me")).StatusCode);

        await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var token = _factory.Emails.LastResetTokenFor(email);
        var check = await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password/check", new { token });
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        Assert.Equal(email, (await check.ReadJsonAsync()).GetProperty("message").GetString());

        await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = "Nouveau123!" });
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, "Nouveau123!")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password/check", new { token })).StatusCode);
    }

    [Fact]
    public async Task AnUnknownAccountDoesNotTellHowManyAttemptsAreLeft()
    {
        var response = await LoginAsync(Api.NewEmail(), "mauvais-mot-de-passe");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False((await response.ReadJsonAsync()).TryGetProperty("remainingAttempts", out _));
    }

    [Fact]
    public async Task TwoFactorAuthenticationAsksForACodeAfterThePassword()
    {
        var email = Api.NewEmail();
        var client = await RegisterAsync(email);
        var secret = await EnableAsync(client);

        var status = await (await client.GetAsync("/api/users/me/2fa")).ReadJsonAsync();
        Assert.True(status.GetProperty("enabled").GetBoolean());
        Assert.Equal(10, status.GetProperty("recoveryCodesLeft").GetInt32());

        var step1 = await (await LoginAsync(email, Api.Password)).ReadJsonAsync();
        Assert.True(step1.GetProperty("twoFactorRequired").GetBoolean());
        Assert.Equal("", step1.GetProperty("token").GetString());
        var challenge = step1.GetProperty("twoFactorToken").GetString();

        var wrong = await _factory.CreateClient().SendAsync(HttpMethod.Post, "/api/auth/login/2fa",
            new { email, twoFactorToken = challenge, code = "000000" }, "fr");
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal("Ce code ne correspond pas.", (await wrong.ReadJsonAsync()).GetProperty("title").GetString());

        var code = Totp.Code(secret, Totp.TimeStep(DateTime.UtcNow) + 1);
        var ok = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login/2fa", new { email, twoFactorToken = challenge, code });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(string.IsNullOrEmpty((await ok.ReadJsonAsync()).GetProperty("token").GetString()));

        var reused = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login/2fa", new { email, twoFactorToken = challenge, code });
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
        Assert.True((await reused.ReadJsonAsync()).GetProperty("expired").GetBoolean());
    }

    [Fact]
    public async Task ARecoveryCodeWorksOnceAndATrustedDeviceSkipsTheCode()
    {
        var email = Api.NewEmail();
        var client = await RegisterAsync(email);
        var enabled = await client.PostAsJsonAsync("/api/users/me/2fa/enable", new { code = await SetupCodeAsync(client) });
        var recovery = (await enabled.ReadJsonAsync()).GetProperty("recoveryCodes").EnumerateArray().First().GetString()!;
        Assert.Matches("^[A-Z0-9]{4}-[A-Z0-9]{4}$", recovery);

        var challenge = await ChallengeAsync(email);
        var withRecovery = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login/2fa",
            new { email, twoFactorToken = challenge, recoveryCode = recovery.ToLowerInvariant(), rememberDevice = true });
        Assert.Equal(HttpStatusCode.OK, withRecovery.StatusCode);
        var deviceToken = (await withRecovery.ReadJsonAsync()).GetProperty("deviceToken").GetString();
        Assert.False(string.IsNullOrEmpty(deviceToken));

        var again = await _factory.CreateClient().PostAsJsonAsync("/api/auth/login/2fa",
            new { email, twoFactorToken = await ChallengeAsync(email), recoveryCode = recovery });
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);
        Assert.Equal(9, (await (await client.GetAsync("/api/users/me/2fa")).ReadJsonAsync()).GetProperty("recoveryCodesLeft").GetInt32());

        var trusted = await (await _factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { email, password = Api.Password, deviceToken })).ReadJsonAsync();
        Assert.False(trusted.GetProperty("twoFactorRequired").GetBoolean());
        Assert.False(string.IsNullOrEmpty(trusted.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task DisablingAndRegeneratingCodesNeedTheCurrentPassword()
    {
        var email = Api.NewEmail();
        var client = await RegisterAsync(email);
        await EnableAsync(client);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/users/me/2fa/recovery-codes", new { password = "mauvais" })).StatusCode);
        var codes = await client.PostAsJsonAsync("/api/users/me/2fa/recovery-codes", new { password = Api.Password });
        Assert.Equal(10, (await codes.ReadJsonAsync()).GetProperty("recoveryCodes").GetArrayLength());

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/users/me/2fa/disable", new { password = "mauvais" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync("/api/users/me/2fa/disable", new { password = Api.Password })).StatusCode);

        var login = await (await LoginAsync(email, Api.Password)).ReadJsonAsync();
        Assert.False(login.GetProperty("twoFactorRequired").GetBoolean());
    }

    [Fact]
    public async Task AWrongFirstCodeDoesNotEnableTwoFactorAuthentication()
    {
        var client = await RegisterAsync(Api.NewEmail());
        await client.PostAsync("/api/users/me/2fa/setup", null);

        var response = await client.PostAsJsonAsync("/api/users/me/2fa/enable", new { code = "12" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False((await (await client.GetAsync("/api/users/me/2fa")).ReadJsonAsync()).GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task ASecondSetupKeepsTheKeyAlreadyShownSoItsCodeEnablesTwoFactor()
    {
        var client = await RegisterAsync(Api.NewEmail());

        var first = await (await client.PostAsync("/api/users/me/2fa/setup", null)).ReadJsonAsync();
        var second = await (await client.PostAsync("/api/users/me/2fa/setup", null)).ReadJsonAsync();
        var secret = first.GetProperty("sharedKey").GetString()!;
        Assert.Equal(secret, second.GetProperty("sharedKey").GetString());

        var code = Totp.Code(secret.Replace(" ", ""), Totp.TimeStep(DateTime.UtcNow));
        var enabled = await client.PostAsJsonAsync("/api/users/me/2fa/enable", new { code });
        Assert.Equal(HttpStatusCode.OK, enabled.StatusCode);
    }

    [Fact]
    public async Task TheDataCanBeDownloadedAsCsvFilesInAZip()
    {
        var client = await RegisterAsync(Api.NewEmail());
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));

        var response = await client.GetAsync("/api/users/me/export/csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
        using var zip = new ZipArchive(await response.Content.ReadAsStreamAsync());
        Assert.Contains(zip.Entries, entry => entry.Name == "sleep-entries.csv");
        using var reader = new StreamReader(zip.GetEntry("sleep-entries.csv")!.Open());
        var lines = (await reader.ReadToEndAsync()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Id,Date,BedTime", lines[0]);
    }

    private async Task<string> SetupCodeAsync(HttpClient client)
    {
        var setup = await (await client.PostAsync("/api/users/me/2fa/setup", null)).ReadJsonAsync();
        var secret = setup.GetProperty("sharedKey").GetString()!.Replace(" ", "");
        Assert.StartsWith("otpauth://totp/SleepTrack:", setup.GetProperty("authenticatorUri").GetString());
        return Totp.Code(secret, Totp.TimeStep(DateTime.UtcNow));
    }

    private static async Task<string> EnableAsync(HttpClient client)
    {
        var setup = await (await client.PostAsync("/api/users/me/2fa/setup", null)).ReadJsonAsync();
        var secret = setup.GetProperty("sharedKey").GetString()!.Replace(" ", "");
        var enabled = await client.PostAsJsonAsync("/api/users/me/2fa/enable", new { code = Totp.Code(secret, Totp.TimeStep(DateTime.UtcNow)) });
        Assert.Equal(HttpStatusCode.OK, enabled.StatusCode);
        return secret;
    }

    private async Task<string> ChallengeAsync(string email) =>
        (await (await LoginAsync(email, Api.Password)).ReadJsonAsync()).GetProperty("twoFactorToken").GetString()!;

    private async Task<HttpClient> RegisterAsync(string email)
    {
        var client = _factory.CreateClient();
        var body = await (await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email))).ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return client;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password });
}
