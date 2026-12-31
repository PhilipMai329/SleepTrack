using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sleeptrack.Models;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests des autorisations.</summary>
public class AuthorizationTests : IClassFixture<SleeptrackApiFactory>
{
    private const string UnknownId = "0123456789abcdef01234567";

    private readonly SleeptrackApiFactory _factory;

    public AuthorizationTests(SleeptrackApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("GET", "/api/admin/users")]
    [InlineData("PUT", "/api/admin/users/" + UnknownId + "/role")]
    [InlineData("POST", "/api/articles")]
    [InlineData("DELETE", "/api/equipment/" + UnknownId)]
    public async Task CallsWithoutATokenAreRefusedWithATranslatedMessage(string method, string url)
    {
        var body = method is "POST" or "PUT" ? new { role = Roles.Administrateur } : null;
        var response = await _factory.CreateClient().SendAsync(new HttpMethod(method), url, body, "fr");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString());
        Assert.Equal("Authentification requise : connectez-vous et envoyez le jeton dans l’en-tête Authorization.",
            (await response.ReadJsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task RegistrationGivesTheUserRoleInTheTokenAndTheProfile()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", Api.Registration(Api.NewEmail()));
        var body = await response.ReadJsonAsync();

        Assert.Equal(Roles.Utilisateur, body.GetProperty("user").GetProperty("role").GetString());
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.GetProperty("token").GetString());
        Assert.Equal(Roles.Utilisateur, token.GetClaim(SleeptrackClaims.Role).Value);
        Assert.Equal(body.GetProperty("user").GetProperty("id").GetString(), token.Subject);
    }

    [Fact]
    public async Task AUserTokenDoesNotOpenAdministratorRoutes()
    {
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();

        var responses = new[]
        {
            await user.SendAsync(HttpMethod.Get, "/api/admin/users", null, "en"),
            await user.SendAsync(HttpMethod.Put, $"/api/admin/users/{userId}/role", new { role = Roles.Administrateur }, "en"),
            await user.SendAsync(HttpMethod.Post, "/api/articles", ArticleBody(), "en"),
            await user.SendAsync(HttpMethod.Put, "/api/articles/" + UnknownId, ArticleBody(), "en"),
            await user.SendAsync(HttpMethod.Delete, "/api/equipment/" + UnknownId, null, "en")
        };

        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("Access denied: this action is reserved for administrators.",
                (await response.ReadJsonAsync()).GetProperty("title").GetString());
        }

        Assert.Equal(Roles.Utilisateur, (await (await user.GetAsync("/api/users/me")).ReadJsonAsync()).GetProperty("role").GetString());
    }

    [Fact]
    public async Task TheCatalogIsPublicButItsChangesAreNot()
    {
        var anonymous = _factory.CreateClient();
        var admin = await _factory.CreateAdminClientAsync();
        var created = await (await admin.PostAsJsonAsync("/api/articles", ArticleBody())).ReadJsonAsync();
        var id = created.GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/articles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync($"/api/articles/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/equipment")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/equipment/" + UnknownId)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsJsonAsync($"/api/articles/{id}", ArticleBody())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync($"/api/articles/{id}")).StatusCode);
    }

    [Fact]
    public async Task AUserCanStillReadTheCatalogAndTheirOwnData()
    {
        var user = await _factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/articles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/equipment")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/sleep-entries")).StatusCode);
    }

    [Fact]
    public async Task AnAdministratorManagesRolesWithImmediateEffect()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();

        var list = (await (await admin.GetAsync("/api/admin/users?pageSize=100")).ReadJsonAsync()).GetProperty("items");
        var listed = Assert.Single(list.EnumerateArray(), item => item.GetProperty("id").GetString() == userId);
        Assert.Equal(Roles.Utilisateur, listed.GetProperty("role").GetString());
        Assert.Equal("Utilisateur", listed.GetProperty("roleLabel").GetString());
        Assert.False(listed.TryGetProperty("passwordHash", out _));

        var promoted = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/role", new { role = Roles.Administrateur });
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        Assert.Equal("Administrateur", (await promoted.ReadJsonAsync()).GetProperty("roleLabel").GetString());

        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/admin/users")).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await admin.PutAsJsonAsync($"/api/admin/users/{userId}/role", new { role = Roles.Utilisateur })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/users")).StatusCode);
    }

    [Fact]
    public async Task RoleChangesAreValidated()
    {
        var admin = await _factory.CreateAdminClientAsync();
        var adminId = await admin.GetUserIdAsync();
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();

        var self = await admin.PutAsJsonAsync($"/api/admin/users/{adminId}/role", new { role = Roles.Utilisateur });
        var unknownRole = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/role", new { role = "SuperAdmin" });
        var missingRole = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/role", new { });
        var unknownUser = await admin.PutAsJsonAsync($"/api/admin/users/{UnknownId}/role", new { role = Roles.Administrateur });

        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.Contains("Vous ne pouvez pas modifier votre propre rôle.", (await self.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.BadRequest, unknownRole.StatusCode);
        Assert.Contains("Rôle inconnu. Valeurs possibles : Utilisateur, Administrateur.", (await unknownRole.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.BadRequest, missingRole.StatusCode);
        Assert.Contains("Indiquez un rôle.", (await missingRole.ReadJsonAsync()).ErrorMessages());
        Assert.Equal(HttpStatusCode.NotFound, unknownUser.StatusCode);
    }

    [Fact]
    public async Task AnAdministratorCanManageTheCatalog()
    {
        var admin = await _factory.CreateAdminClientAsync();

        var created = await admin.PostAsJsonAsync("/api/articles", ArticleBody());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.ReadJsonAsync()).GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/articles/{id}")).StatusCode);
    }

    [Fact]
    public async Task ATokenSignedWithAnotherKeyIsRefused()
    {
        var userId = await (await _factory.CreateUserClientAsync()).GetUserIdAsync();
        var options = _factory.Services.GetRequiredService<JwtOptions>();
        var forged = CreateToken(userId, Roles.Administrateur, new SymmetricSecurityKey(new byte[64]),
            options, DateTime.UtcNow.AddHours(1));

        var response = await ClientWith(forged).GetAsync("/api/admin/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnExpiredTokenIsRefusedWithItsOwnMessage()
    {
        var userId = await (await _factory.CreateUserClientAsync()).GetUserIdAsync();
        var options = _factory.Services.GetRequiredService<JwtOptions>();
        var expired = CreateToken(userId, Roles.Utilisateur, options.SigningKey, options, DateTime.UtcNow.AddMinutes(-10));

        var response = await ClientWith(expired).GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Votre session a expiré. Reconnectez-vous.",
            (await response.ReadJsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task TheTokenOfADeletedAccountIsRefused()
    {
        var user = await _factory.CreateUserClientAsync();
        var userId = await user.GetUserIdAsync();
        lock (_factory.Store.Gate)
        {
            _factory.Store.Users.RemoveAll(item => item.Id == userId);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/users/me")).StatusCode);
    }

    [Fact]
    public async Task TheRoleClaimOfTheTokenCannotGrantAdministratorAccess()
    {
        var userId = await (await _factory.CreateUserClientAsync()).GetUserIdAsync();
        var options = _factory.Services.GetRequiredService<JwtOptions>();
        var token = CreateToken(userId, Roles.Administrateur, options.SigningKey, options, DateTime.UtcNow.AddHours(1));

        Assert.Equal(HttpStatusCode.Forbidden, (await ClientWith(token).GetAsync("/api/admin/users")).StatusCode);
    }

    private HttpClient ClientWith(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private string CreateToken(string userId, string role, SecurityKey key, JwtOptions options, DateTime expires)
    {
        string stamp;
        lock (_factory.Store.Gate)
        {
            stamp = _factory.Store.Users.Single(user => user.Id == userId).SecurityStamp;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = expires.AddHours(-1),
            NotBefore = expires.AddHours(-1),
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(SleeptrackClaims.Role, role),
                new Claim(SleeptrackClaims.SecurityStamp, stamp)
            ]),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
    }

    private static object ArticleBody() => new
    {
        title = "Dormir mieux en hiver",
        slug = "dormir-mieux-en-hiver-" + Guid.NewGuid().ToString("N"),
        type = "Conseil",
        body = "Gardez des heures de coucher régulières."
    };
}
