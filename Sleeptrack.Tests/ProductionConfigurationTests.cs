using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Sleeptrack.Services;

namespace Sleeptrack.Tests;

/// <summary>Tests de la configuration de production.</summary>
public class ProductionConfigurationTests
{
    [Fact]
    public void ACompleteProductionConfigurationHasNoProblem()
    {
        var problems = Check("Production", new()
        {
            ["Stripe:SecretKey"] = "sk_test_exemple",
            ["Stripe:WebhookSecret"] = "whsec_exemple",
            ["Email:Smtp:Host"] = "smtp.exemple.com",
            ["Email:FromAddress"] = "no-reply@exemple.com"
        });

        Assert.Empty(problems);
    }

    [Fact]
    public void MissingStripeAndSmtpAreReportedInProduction()
    {
        var problems = Check("Production", new());

        Assert.Contains(problems, problem => problem.StartsWith("Stripe:SecretKey n'est pas configurée"));
        Assert.Contains(problems, problem => problem.StartsWith("Email:Smtp:Host n'est pas configuré"));
    }

    [Fact]
    public void DevelopmentDoesNotRequireStripeOrSmtp()
    {
        Assert.Empty(Check("Development", new()));
    }

    [Fact]
    public void IncompleteSettingsAreReportedEverywhere()
    {
        var problems = Check("Development", new()
        {
            ["Stripe:SecretKey"] = "sk_live_exemple",
            ["Email:Smtp:Host"] = "smtp.exemple.com"
        });

        Assert.Contains(problems, problem => problem.Contains("sans Stripe:WebhookSecret"));
        Assert.Contains(problems, problem => problem.Contains("sk_live_"));
        Assert.Contains(problems, problem => problem.Contains("sans Email:FromAddress"));
    }

    [Fact]
    public void NoValueIsWrittenInTheMessages()
    {
        var problems = Check("Production", new()
        {
            ["Stripe:SecretKey"] = "sk_live_secret_tres_prive",
            ["Email:Smtp:Host"] = "smtp.prive.example"
        });

        Assert.DoesNotContain(problems, problem => problem.Contains("tres_prive") || problem.Contains("prive.example"));
    }

    private static List<string> Check(string environmentName, Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return ProductionConfigurationCheck.FindProblems(configuration, new TestEnvironment(environmentName));
    }

    private sealed class TestEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Sleeptrack";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
