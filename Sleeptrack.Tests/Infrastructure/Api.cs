namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Aides pour appeler l'API dans les tests.</summary>
public static class Api
{
    public const string Password = "Secret123!";

    public static readonly DateOnly ReferenceDate = new(2026, 1, 15);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string NewEmail() => $"user-{Guid.NewGuid():N}@test.local";

    public static object Registration(string email, decimal targetSleepHours = 8m) => new
    {
        email,
        password = Password,
        dateOfBirth = "2000-05-12",
        timeZone = "America/Toronto",
        targetSleepHours,
        goal = "Mieux dormir",
        consent = true
    };

    public static async Task<HttpClient> CreateUserClientAsync(this SleeptrackApiFactory factory, decimal targetSleepHours = 8m)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", Registration(NewEmail(), targetSleepHours));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return client;
    }

    public static async Task<HttpClient> CreateAdminClientAsync(this SleeptrackApiFactory factory)
    {
        var client = await factory.CreateUserClientAsync();
        factory.SetRole(await client.GetUserIdAsync(), Sleeptrack.Models.Roles.Administrateur);
        return client;
    }

    public static void SetRole(this SleeptrackApiFactory factory, string userId, string role)
    {
        lock (factory.Store.Gate)
        {
            factory.Store.Users.Single(user => user.Id == userId).Role = role;
        }
    }

    public static async Task<string> GetUserIdAsync(this HttpClient client)
    {
        var me = await (await client.GetAsync("/api/users/me")).ReadJsonAsync();
        return me.GetProperty("id").GetString()!;
    }

    public static object Night(DateOnly date, int bedHour = 22, int wakeHour = 6, int quality = 10, int refreshment = 10) => new
    {
        date = date.ToString("yyyy-MM-dd"),
        bedTime = date.AddDays(-1).ToDateTime(new TimeOnly(bedHour, 0)).ToString("yyyy-MM-ddTHH:mm:ss"),
        wakeTime = date.ToDateTime(new TimeOnly(wakeHour, 0)).ToString("yyyy-MM-ddTHH:mm:ss"),
        sleepOnsetMinutes = 0,
        awakenings = 0,
        qualityRating = quality,
        refreshmentRating = refreshment
    };

    public static object BestHabits(DateOnly date) => new
    {
        date = date.ToString("yyyy-MM-dd"),
        caffeineLastTime = 6,
        alcoholDrinks = 0,
        screenMinutesBeforeBed = 15,
        exerciseMinutes = 30,
        stressLevel = 1,
        napMinutes = 0
    };

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<JsonElement>(Json);
    }

    public static Task<HttpResponseMessage> SendAsync(this HttpClient client, HttpMethod method, string url,
        object? body, string language)
    {
        var request = new HttpRequestMessage(method, url);
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        request.Headers.AcceptLanguage.ParseAdd(language);
        return client.SendAsync(request);
    }

    public static List<string> ErrorMessages(this JsonElement problem)
    {
        return problem.GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray())
            .Select(message => message.GetString()!)
            .ToList();
    }
}
