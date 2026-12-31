namespace Sleeptrack.Tests;

/// <summary>Tests du compte.</summary>
public class AccountApiTests : IClassFixture<SleeptrackApiFactory>
{
    private const string NewPassword = "Nouveau123!";

    private readonly SleeptrackApiFactory _factory;

    public AccountApiTests(SleeptrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RegistrationGivesTenCreditsAndTheAccountCanLogIn()
    {
        var email = Api.NewEmail();
        var client = await RegisterAsync(email);

        var credits = await (await client.GetAsync("/api/credits")).ReadJsonAsync();
        Assert.Equal(10, credits.GetProperty("balance").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Api.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, "mauvais-mot-de-passe")).StatusCode);
    }

    [Fact]
    public async Task RegistrationWithoutConsentIsRefused()
    {
        var email = Api.NewEmail();
        var response = await _factory.CreateClient().SendAsync(HttpMethod.Post, "/api/auth/register", new
        {
            email,
            password = Api.Password,
            dateOfBirth = "2000-05-12",
            timeZone = "America/Toronto",
            targetSleepHours = 8m,
            consent = false
        }, "fr");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors").GetProperty("Consent");
        Assert.False(string.IsNullOrWhiteSpace(errors[0].GetString()));
        Assert.NotEqual("Register_Consent_Required", errors[0].GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Api.Password)).StatusCode);
    }

    [Fact]
    public async Task AForgottenPasswordCanBeReplacedWithTheEmailedLink()
    {
        var email = Api.NewEmail();
        var oldSession = await RegisterAsync(email);

        var forgot = await _factory.CreateClient().SendAsync(HttpMethod.Post, "/api/auth/forgot-password", new { email }, "en");
        Assert.Equal(HttpStatusCode.Accepted, forgot.StatusCode);
        Assert.Equal("If an account exists for this address, a reset link has just been sent to it. It is valid for 2 hours. Remember to check your spam folder.",
            (await forgot.ReadJsonAsync()).GetProperty("message").GetString());

        var message = Assert.Single(_factory.Emails.SentTo(email));
        Assert.Equal("Reset your SleepTrack password", message.Subject);
        var token = _factory.Emails.LastResetTokenFor(email);

        var reset = await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal("Votre mot de passe a été modifié. Vous pouvez maintenant vous connecter.",
            (await reset.ReadJsonAsync()).GetProperty("message").GetString());

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Api.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await oldSession.GetAsync("/api/users/me")).StatusCode);

        var reused = await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = "Encore123!" });
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
        Assert.Contains("Ce lien de réinitialisation n’est plus valide ou a déjà été utilisé. Demandez-en un nouveau.",
            (await reused.ReadJsonAsync()).ErrorMessages());
    }

    [Fact]
    public async Task ThePasswordCanBeChangedFromTheProfileWithTheCurrentOne()
    {
        var email = Api.NewEmail();
        var oldSession = await RegisterAsync(email);

        var wrong = await oldSession.SendAsync(HttpMethod.Put, "/api/users/me/password",
            new { currentPassword = "mauvais-mot-de-passe", newPassword = NewPassword }, "fr");
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Contains("Le mot de passe actuel est incorrect. Votre mot de passe n’a pas été changé.",
            (await wrong.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Api.Password)).StatusCode);

        var changed = await oldSession.PutAsJsonAsync("/api/users/me/password",
            new { currentPassword = Api.Password, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var newToken = (await changed.ReadJsonAsync()).GetProperty("token").GetString();

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Api.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, NewPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await oldSession.GetAsync("/api/users/me")).StatusCode);
        var newSession = _factory.CreateClient();
        newSession.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
        Assert.Equal(HttpStatusCode.OK, (await newSession.GetAsync("/api/users/me")).StatusCode);
    }

    [Fact]
    public async Task ATooShortNewPasswordIsRefused()
    {
        var client = await RegisterAsync(Api.NewEmail());

        var response = await client.PutAsJsonAsync("/api/users/me/password",
            new { currentPassword = Api.Password, newPassword = "court" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnUnknownAddressGetsTheSameAnswerAndNoEmail()
    {
        var email = Api.NewEmail();

        var forgot = await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });

        Assert.Equal(HttpStatusCode.Accepted, forgot.StatusCode);
        Assert.Equal("Si un compte existe pour cette adresse, un lien de réinitialisation vient d’y être envoyé. Il est valide pendant 2 heures. Pensez à vérifier vos courriels indésirables.",
            (await forgot.ReadJsonAsync()).GetProperty("message").GetString());
        Assert.Empty(_factory.Emails.SentTo(email));
    }

    [Fact]
    public async Task AnExpiredLinkIsRefused()
    {
        var email = Api.NewEmail();
        await RegisterAsync(email);
        await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var token = _factory.Emails.LastResetTokenFor(email);
        var userId = UserIdOf(email);
        lock (_factory.Store.Gate)
        {
            _factory.Store.PasswordResetTokens.Single(item => item.UserId == userId).ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        }

        var reset = await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Api.Password)).StatusCode);
    }

    [Fact]
    public async Task OnlyTheLatestLinkWorks()
    {
        var email = Api.NewEmail();
        await RegisterAsync(email);
        await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var first = _factory.Emails.LastResetTokenFor(email);
        await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var second = _factory.Emails.LastResetTokenFor(email);

        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token = first, newPassword = NewPassword })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await _factory.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token = second, newPassword = NewPassword })).StatusCode);
    }

    [Fact]
    public async Task OnlyTheHashOfTheTokenIsStored()
    {
        var email = Api.NewEmail();
        await RegisterAsync(email);
        await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var token = _factory.Emails.LastResetTokenFor(email);
        var userId = UserIdOf(email);

        lock (_factory.Store.Gate)
        {
            var stored = _factory.Store.PasswordResetTokens.Single(item => item.UserId == userId);
            Assert.NotEqual(token, stored.TokenHash);
            Assert.Equal(64, stored.TokenHash.Length);
            Assert.InRange(stored.ExpiresAt, DateTime.UtcNow.AddHours(1.9), DateTime.UtcNow.AddHours(2.1));
        }
    }

    [Fact]
    public async Task DeletingTheAccountRequiresTheCurrentPassword()
    {
        var client = await RegisterAsync(Api.NewEmail());

        var wrong = await DeleteAccountAsync(client, "mauvais-mot-de-passe");
        var missing = await DeleteAccountAsync(client, null);

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Contains("Le mot de passe est incorrect. Votre compte n’a pas été supprimé.", (await wrong.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Contains("Saisissez votre mot de passe actuel.", (await missing.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me")).StatusCode);
    }

    [Fact]
    public async Task DeletingTheAccountRemovesAllItsData()
    {
        var email = Api.NewEmail();
        var client = await RegisterAsync(email);
        var userId = UserIdOf(email);
        var other = await _factory.CreateUserClientAsync();
        var otherId = await other.GetUserIdAsync();
        var admin = await _factory.CreateAdminClientAsync();

        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        await client.PostAsJsonAsync("/api/habit-entries", Api.BestHabits(Api.ReferenceDate));
        var report = await (await client.PostAsJsonAsync("/api/reports", new { startDate = "2026-01-01", endDate = "2026-01-31" })).ReadJsonAsync();
        var reportId = report.GetProperty("id").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/reports/{reportId}/pdf")).StatusCode);
        await client.PostAsync("/api/orders/checkout", null);
        await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var article = await (await admin.PostAsJsonAsync("/api/articles", new
        {
            title = "Bien dormir",
            slug = "bien-dormir-" + Guid.NewGuid().ToString("N"),
            type = "Conseil",
            body = "Des heures régulières."
        })).ReadJsonAsync();
        lock (_factory.Store.Gate)
        {
            _factory.Store.Articles.Single(item => item.Id == article.GetProperty("id").GetString()).AuthorUserId = userId;
        }
        await other.PostAsJsonAsync("/api/sleep-entries", Api.Night(Api.ReferenceDate));
        Assert.True(Directory.Exists(Path.Combine(_factory.PdfDirectory, reportId)));

        var response = await DeleteAccountAsync(client, Api.Password);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        lock (_factory.Store.Gate)
        {
            var store = _factory.Store;
            Assert.DoesNotContain(store.Users, item => item.Id == userId);
            Assert.DoesNotContain(store.SleepEntries, item => item.UserId == userId);
            Assert.DoesNotContain(store.HabitEntries, item => item.UserId == userId);
            Assert.DoesNotContain(store.SleepScores, item => item.UserId == userId);
            Assert.DoesNotContain(store.CreditTransactions, item => item.UserId == userId);
            Assert.DoesNotContain(store.Orders, item => item.UserId == userId);
            Assert.DoesNotContain(store.Reports, item => item.UserId == userId);
            Assert.DoesNotContain(store.PasswordResetTokens, item => item.UserId == userId);

            Assert.Null(store.Articles.Single(item => item.Id == article.GetProperty("id").GetString()).AuthorUserId);
            Assert.Contains(store.SleepEntries, item => item.UserId == otherId);
        }

        Assert.False(Directory.Exists(Path.Combine(_factory.PdfDirectory, reportId)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Api.Password)).StatusCode);

        var again = await RegisterAsync(email);
        Assert.Equal(10, (await (await again.GetAsync("/api/credits")).ReadJsonAsync()).GetProperty("balance").GetInt32());
    }

    private async Task<HttpClient> RegisterAsync(string email)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", Api.Registration(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await response.ReadJsonAsync()).GetProperty("token").GetString());
        return client;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password });

    private static Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string? password)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me")
        {
            Content = JsonContent.Create(password == null ? new { } : (object)new { password })
        };
        return client.SendAsync(request);
    }

    private string UserIdOf(string email)
    {
        lock (_factory.Store.Gate)
        {
            return _factory.Store.Users.Single(user => user.Email == email).Id!;
        }
    }
}
