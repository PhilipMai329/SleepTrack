namespace Sleeptrack.Tests;

/// <summary>Tests de l'assistant d'aide.</summary>
public class AssistantApiTests
{
    [Theory]
    [InlineData("fr", "Score de sommeil", "Durée sur 40", "diagnostic")]
    [InlineData("en", "Sleep score", "Duration out of 40", "diagnosis")]
    [InlineData("es", "Puntuación de sueño", "Duración sobre 40", "diagnóstico")]
    public async Task AnonymousQuestionUsesTheRequestedLanguageAndPublicDocumentation(string language,
        string source, string expected, string warning)
    {
        using var factory = new SleeptrackApiFactory();
        using var client = factory.CreateClient();
        var response = await client.SendAsync(HttpMethod.Post, "/api/assistant", new { question = "Comment fonctionne le score ?" }, language);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await response.ReadJsonAsync();
        Assert.Contains(expected, answer.GetProperty("answer").GetString());
        Assert.Equal(source, answer.GetProperty("sources")[0].GetString());
        var config = await (await client.SendAsync(HttpMethod.Get, "/api/assistant", null, language)).ReadJsonAsync();
        Assert.Equal(600, config.GetProperty("maximumLength").GetInt32());
        Assert.Equal(10, config.GetProperty("questionsPerHour").GetInt32());
        var texts = await (await client.SendAsync(HttpMethod.Get, "/api/texts", null, language)).ReadJsonAsync();
        Assert.Contains(warning, texts.GetProperty("texts").GetProperty("Assistant_Disclaimer").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("?")]
    public async Task InvalidQuestionsNeverReachTheProvider(string question)
    {
        using var factory = new SleeptrackApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/assistant", new { question });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.Assistant.Calls);
    }

    [Fact]
    public async Task OversizedQuestionNeverReachesTheProvider()
    {
        using var factory = new SleeptrackApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/assistant", new { question = new string('a', 601) });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.Assistant.Calls);
    }

    [Fact]
    public async Task PersonalAccountDataIsNeverSentToTheAssistant()
    {
        using var factory = new SleeptrackApiFactory();
        using var client = await factory.CreateUserClientAsync();
        await client.PostAsJsonAsync("/api/sleep-entries", Api.Night(new DateOnly(2026, 1, 15)));
        var response = await client.PostAsJsonAsync("/api/assistant", new { question = "Comment utiliser les crédits ?", email = "prive@exemple.test", userId = "ignore" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Comment utiliser les crédits ?", factory.Assistant.LastQuestion);
        var payload = JsonSerializer.Serialize(factory.Assistant.LastDocumentation);
        Assert.DoesNotContain("prive@exemple.test", payload);
        Assert.DoesNotContain("2026-01-15", payload);
        Assert.DoesNotContain(await client.GetUserIdAsync(), payload);
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("timeout")]
    [InlineData("missing")]
    [InlineData("invented-topic")]
    public async Task ProviderFailureOrUnknownContentReturnsClearUnavailableMessage(string failure)
    {
        using var factory = new SleeptrackApiFactory();
        if (failure == "failure") factory.Assistant.Failure = new HttpRequestException();
        if (failure == "timeout") factory.Assistant.Failure = new TaskCanceledException();
        if (failure == "missing") factory.Assistant.TopicIds = null;
        if (failure == "invented-topic") factory.Assistant.TopicIds = ["<script>medical advice</script>"];
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/assistant", new { question = "Comment utiliser le site ?" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("indisponible", (await response.ReadJsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task OutOfScopeQuestionUsesAPrewrittenResponse()
    {
        using var factory = new SleeptrackApiFactory();
        factory.Assistant.TopicIds = [];
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/assistant", new { question = "Quel médicament dois-je prendre ?" });
        var answer = await response.ReadJsonAsync();
        Assert.Equal("OutOfScope", answer.GetProperty("status").GetString());
        Assert.Contains("ne peux pas", answer.GetProperty("answer").GetString());
        Assert.Equal(0, answer.GetProperty("sources").GetArrayLength());
    }

    [Fact]
    public async Task MultipleTopicsReturnOnlyReviewedDocumentation()
    {
        using var factory = new SleeptrackApiFactory();
        factory.Assistant.TopicIds = ["Reports", "Habits", "Reports"];
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/assistant", new { question = "Comment utiliser les rapports et habitudes ?" });
        var answer = await response.ReadJsonAsync();
        Assert.Equal(2, answer.GetProperty("sources").GetArrayLength());
        Assert.Contains("1 crédit", answer.GetProperty("answer").GetString());
        Assert.Contains("ne s’ajoute pas", answer.GetProperty("answer").GetString());
    }

    [Fact]
    public async Task QuestionLimitIsSeparateForEachAuthenticatedUser()
    {
        using var factory = new SleeptrackApiFactory();
        using var first = await factory.CreateUserClientAsync();
        using var second = await factory.CreateUserClientAsync();
        for (int index = 0; index < 10; index++)
            Assert.Equal(HttpStatusCode.OK, (await first.PostAsJsonAsync("/api/assistant", new { question = "Mon score ?" })).StatusCode);

        var blocked = await first.PostAsJsonAsync("/api/assistant", new { question = "Mon score ?" });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.NotNull(blocked.Headers.RetryAfter);
        Assert.Equal(10, factory.Assistant.Calls);
        Assert.Equal(HttpStatusCode.OK, (await second.PostAsJsonAsync("/api/assistant", new { question = "Mon score ?" })).StatusCode);
    }

    [Fact]
    public async Task AnonymousQuestionLimitAlsoApplies()
    {
        using var factory = new SleeptrackApiFactory();
        using var client = factory.CreateClient();
        for (int index = 0; index < 10; index++)
            await client.PostAsJsonAsync("/api/assistant", new { question = "Le score ?" });
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await client.PostAsJsonAsync("/api/assistant", new { question = "Le score ?" })).StatusCode);
        Assert.Equal(10, factory.Assistant.Calls);
    }

    [Fact]
    public async Task InvalidQuestionsDoNotUseTheQuestionLimit()
    {
        using var factory = new SleeptrackApiFactory();
        using var client = factory.CreateClient();
        for (int index = 0; index < 15; index++)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/assistant", new { question = "?" })).StatusCode);

        for (int index = 0; index < 10; index++)
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/assistant", new { question = "Le score ?" })).StatusCode);
        Assert.Equal(10, factory.Assistant.Calls);
    }

    [Theory]
    [InlineData("fr", "Comment acheter des crédits ?", "Achat de crédits")]
    [InlineData("en", "How do I buy credits?", "Buying credits")]
    [InlineData("es", "¿Cómo comprar créditos?", "Compra de créditos")]
    [InlineData("fr", "J'ai oublié mon mot de passe", "Sécurité du compte")]
    [InlineData("fr", "Comment supprimer mon compte et exporter mes données ?", "Export et suppression des données")]
    public async Task WithoutGroqKeywordsChooseTheDocumentation(string language, string question, string source)
    {
        using var factory = new SleeptrackApiFactory();
        factory.Assistant.IsConfigured = false;
        using var client = factory.CreateClient();
        var response = await client.SendAsync(HttpMethod.Post, "/api/assistant", new { question }, language);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await response.ReadJsonAsync();
        Assert.Equal("Answered", answer.GetProperty("status").GetString());
        Assert.Contains(source, answer.GetProperty("sources").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal(0, factory.Assistant.Calls);
    }

    [Theory]
    [InlineData("Quel médicament prendre pour mon score de sommeil ?")]
    [InlineData("Quelle est la capitale du Japon ?")]
    public async Task WithoutGroqMedicalOrUnrelatedQuestionsAreOutOfScope(string question)
    {
        using var factory = new SleeptrackApiFactory();
        factory.Assistant.IsConfigured = false;
        using var client = factory.CreateClient();
        var answer = await (await client.PostAsJsonAsync("/api/assistant", new { question })).ReadJsonAsync();
        Assert.Equal("OutOfScope", answer.GetProperty("status").GetString());
        Assert.Equal(0, answer.GetProperty("sources").GetArrayLength());
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    [InlineData("es")]
    public async Task EveryDocumentationTopicIsTranslated(string language)
    {
        using var factory = new SleeptrackApiFactory();
        using var client = factory.CreateClient();
        var texts = (await (await client.SendAsync(HttpMethod.Get, "/api/texts", null, language)).ReadJsonAsync()).GetProperty("texts");
        foreach (var id in new[] { "Scores", "Habits", "Reports", "Credits", "Mascot", "Languages", "Account", "Security", "Data", "Content" })
        {
            Assert.False(string.IsNullOrWhiteSpace(texts.GetProperty("Assistant_Doc_" + id).GetString()));
            Assert.False(string.IsNullOrWhiteSpace(texts.GetProperty("Assistant_Doc_" + id + "_Title").GetString()));
        }
        Assert.DoesNotContain("Accept-Language", texts.GetProperty("Assistant_Doc_Languages").GetString());
    }
}
