using System.Net;
using Hostpanel.Sdk.Plugins.SignIn;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Enums;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Application;

/// <summary>The client secret, the code and the access token never reach a log line, an exception or a printed value.</summary>
public sealed class SecretLeakTests
{
    /// <summary>The values that must never be printed.</summary>
    private static readonly string[] Secrets = [GitHubSamples.ClientSecret, GitHubSamples.AccessToken, GitHubSamples.Code, GitHubSamples.CodeVerifier];

    /// <summary>Asserts a text holds none of the secrets.</summary>
    /// <param name="text">The text.</param>
    private static void AssertClean(string text)
    {
        foreach (var secret in Secrets)
        {
            Assert.DoesNotContain(secret, text, StringComparison.Ordinal);
        }
    }

    /// <summary>Every failure path logs without a secret.</summary>
    /// <param name="scenario">Which failure is set up.</param>
    [Theory]
    [InlineData("bad-code")]
    [InlineData("bad-client")]
    [InlineData("user-401")]
    [InlineData("user-500")]
    [InlineData("emails-404")]
    [InlineData("success")]
    public async Task Logs_NeverHoldASecret(string scenario)
    {
        var harness = new PluginHarness();
        var server = harness.Server;
        var token = scenario switch
        {
            "bad-code" => GitHubSamples.BadCodeAnswer,
            "bad-client" => GitHubSamples.BadClientAnswer,
            _ => GitHubSamples.TokenAnswer,
        };
        server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, token);
        server.Reply(
            HttpMethod.Get,
            GitHubSamples.UserPath,
            scenario switch { "user-401" => HttpStatusCode.Unauthorized, "user-500" => HttpStatusCode.InternalServerError, _ => HttpStatusCode.OK },
            scenario == "user-401" ? GitHubSamples.BadCredentialsAnswer : GitHubSamples.UserAnswer);
        server.Reply(
            HttpMethod.Get,
            GitHubSamples.EmailsPath,
            scenario == "emails-404" ? HttpStatusCode.NotFound : HttpStatusCode.OK,
            scenario == "emails-404" ? GitHubSamples.NotFoundAnswer : GitHubSamples.EmailsAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        AssertClean(harness.Logger.AllText);
        AssertClean(result.ToString());
        Assert.DoesNotContain("octocat@github.com", harness.Logger.AllText, StringComparison.Ordinal);
    }

    /// <summary>The printed forms of the values that carry a secret show the mask.</summary>
    [Fact]
    public void ToString_NeverPrintsASecret()
    {
        var options = new GitHubClientOptions(GitHubSamples.ClientId, GitHubSamples.ClientSecret, true);
        var token = new GitHubAccessToken(GitHubSamples.AccessToken);
        var identity = new ExternalIdentity("1", "octocat@github.com", true, "monalisa octocat", null);

        AssertClean(options.ToString() ?? string.Empty);
        AssertClean(token.ToString());
        AssertClean(GitHubSamples.Callback().ToString());
        Assert.DoesNotContain("octocat@github.com", identity.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("octocat@github.com", new GitHubEmail("octocat@github.com", true, true).ToString(), StringComparison.Ordinal);
    }

    /// <summary>A failure exception is built from fixed words and the status only.</summary>
    [Fact]
    public void Exception_HoldsNoSecret()
    {
        var exception = new GitHubApiException("exchange code", GitHubFailureKind.Unauthorized, 200);

        AssertClean(exception.ToString());
        Assert.Equal("GitHub exchange code failed: Unauthorized (HTTP status 200).", exception.Message);
    }

    /// <summary>A missing setting names the setting, never the configured value.</summary>
    [Fact]
    public async Task NotConfigured_MessageNamesNoValue()
    {
        var harness = new PluginHarness().With("client_id", null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => harness.Plugin().CreateChallengeAsync(GitHubSamples.Challenge(), CancellationToken.None));

        AssertClean(exception.Message);
    }
}
