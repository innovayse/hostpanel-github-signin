using System.Net;
using Hostpanel.Sdk.Plugins.SignIn;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Application;

/// <summary>
/// <see cref="Innovayse.Hostpanel.Plugins.GitHubSignIn.Application.GitHubSignInPlugin.CompleteAsync"/> against the stub
/// GitHub server, with answers taken from GitHub's documentation.
/// </summary>
public sealed class GitHubCompleteTests
{
    /// <summary>A first sign-in answers the numeric id as the subject, the primary verified email and the display name.</summary>
    [Fact]
    public async Task CompleteAsync_FirstSignIn_AnswersTheVerifiedIdentity()
    {
        var harness = new PluginHarness().SignsIn();

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Null(result.Failure);
        var identity = result.Identity!;
        Assert.Equal("1", identity.Subject);
        Assert.Equal("octocat@github.com", identity.Email);
        Assert.True(identity.EmailVerified);
        Assert.Equal("monalisa octocat", identity.GivenName);
        Assert.Null(identity.FamilyName);
    }

    /// <summary>The token request carries the client, the code, the callback address and the PKCE verifier, and asks for JSON.</summary>
    [Fact]
    public async Task CompleteAsync_ExchangesTheCodeWithThePkceVerifier()
    {
        var harness = new PluginHarness().SignsIn();

        await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        var token = harness.Server.Requests.Single(r => r.Path == GitHubSamples.TokenPath);
        Assert.Equal("github.com", token.Host);
        Assert.Equal(HttpMethod.Post, token.Method);
        Assert.Contains("application/json", token.Headers["Accept"], StringComparison.Ordinal);
        Assert.Contains("client_id=" + Uri.EscapeDataString(GitHubSamples.ClientId), token.Body, StringComparison.Ordinal);
        Assert.Contains("code=" + GitHubSamples.Code, token.Body, StringComparison.Ordinal);
        Assert.Contains("code_verifier=" + GitHubSamples.CodeVerifier, token.Body, StringComparison.Ordinal);
        Assert.Contains("redirect_uri=" + Uri.EscapeDataString(GitHubSamples.RedirectUri.AbsoluteUri), token.Body, StringComparison.Ordinal);
    }

    /// <summary>Every API call sends the token as a bearer credential with the User-Agent and the API version GitHub requires.</summary>
    [Fact]
    public async Task CompleteAsync_ApiCallsCarryTheRequiredHeaders()
    {
        var harness = new PluginHarness().SignsIn();

        await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        foreach (var call in harness.Server.Requests.Where(r => r.Path != GitHubSamples.TokenPath))
        {
            Assert.Equal("api.github.com", call.Host);
            Assert.Equal("Bearer " + GitHubSamples.AccessToken, call.Headers["Authorization"]);
            Assert.False(string.IsNullOrWhiteSpace(call.Headers["User-Agent"]));
            Assert.Equal("2022-11-28", call.Headers["X-GitHub-Api-Version"]);
        }

        Assert.Equal(1, harness.Server.Count(HttpMethod.Get, GitHubSamples.UserPath));
        Assert.Equal(1, harness.Server.Count(HttpMethod.Get, GitHubSamples.EmailsPath));
    }

    /// <summary>A returning person whose login was renamed answers the same subject, so the host finds the same link.</summary>
    [Fact]
    public async Task CompleteAsync_ReturningSignInWithRenamedLogin_AnswersTheSameSubject()
    {
        var first = await new PluginHarness().SignsIn().Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);
        var again = await new PluginHarness().SignsIn(user: GitHubSamples.RenamedUserAnswer).Plugin()
            .CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(first.Identity!.Subject, again.Identity!.Subject);
    }

    /// <summary>A wrong, reused or expired code (HTTP 200 with an error) is an invalid token, and nothing else is called.</summary>
    [Fact]
    public async Task CompleteAsync_ErrorInTokenAnswer_IsInvalidToken()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.BadCodeAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.InvalidToken, result.Failure);
        Assert.Null(result.Identity);
        Assert.Equal(0, harness.Server.Count(HttpMethod.Get, GitHubSamples.UserPath));
    }

    /// <summary>A wrong client id or secret is a configuration problem, not the person's.</summary>
    [Fact]
    public async Task CompleteAsync_WrongClientCredentials_IsNotConfigured()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.BadClientAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.NotConfigured, result.Failure);
    }

    /// <summary>A primary email that is not verified is never passed on, not even the verified secondary one.</summary>
    [Fact]
    public async Task CompleteAsync_UnverifiedPrimaryEmail_AnswersNoVerifiedEmail()
    {
        var harness = new PluginHarness().SignsIn(emails: GitHubSamples.UnverifiedPrimaryAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        var identity = result.Identity!;
        Assert.Equal("1", identity.Subject);
        Assert.Null(identity.Email);
        Assert.False(identity.EmailVerified);
    }

    /// <summary>Among several addresses, the primary verified one is chosen; the public profile email never is.</summary>
    [Fact]
    public async Task CompleteAsync_SeveralEmails_ChoosesThePrimaryVerifiedOne()
    {
        var harness = new PluginHarness().SignsIn(emails: GitHubSamples.SeveralEmailsAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal("octocat@github.com", result.Identity!.Email);
        Assert.True(result.Identity.EmailVerified);
        Assert.NotEqual("public-profile@example.com", result.Identity.Email);
    }

    /// <summary>When GitHub refuses the email list (a missing scope), the person signs in without an email.</summary>
    [Fact]
    public async Task CompleteAsync_EmailListRefused_AnswersIdentityWithoutEmail()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.TokenAnswer);
        harness.Server.Reply(HttpMethod.Get, GitHubSamples.UserPath, HttpStatusCode.OK, GitHubSamples.UserAnswer);
        harness.Server.Reply(HttpMethod.Get, GitHubSamples.EmailsPath, HttpStatusCode.NotFound, GitHubSamples.NotFoundAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Null(result.Identity!.Email);
        Assert.False(result.Identity.EmailVerified);
    }

    /// <summary>A server error, a rate limit or a dropped connection on the user read is an unavailable provider.</summary>
    /// <param name="status">The answered status; 0 drops the connection.</param>
    [Theory]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(429)]
    [InlineData(0)]
    public async Task CompleteAsync_UserReadFails_IsProviderUnavailable(int status)
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.TokenAnswer);
        if (status == 0)
        {
            harness.Server.Drop(HttpMethod.Get, GitHubSamples.UserPath);
        }
        else
        {
            harness.Server.Reply(HttpMethod.Get, GitHubSamples.UserPath, (HttpStatusCode)status, "{}");
        }

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.ProviderUnavailable, result.Failure);
        Assert.Null(result.Identity);
    }

    /// <summary>A spent rate limit (403 with no calls left) is an unavailable provider, not a missing email.</summary>
    [Fact]
    public async Task CompleteAsync_RateLimitOnEmails_IsProviderUnavailable()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.TokenAnswer);
        harness.Server.Reply(HttpMethod.Get, GitHubSamples.UserPath, HttpStatusCode.OK, GitHubSamples.UserAnswer);
        harness.Server.Reply(
            HttpMethod.Get,
            GitHubSamples.EmailsPath,
            HttpStatusCode.Forbidden,
            """{"message":"API rate limit exceeded"}""",
            new Dictionary<string, string> { ["x-ratelimit-remaining"] = "0" });

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.ProviderUnavailable, result.Failure);
    }

    /// <summary>The token endpoint unreachable is an unavailable provider.</summary>
    [Fact]
    public async Task CompleteAsync_TokenEndpointUnreachable_IsProviderUnavailable()
    {
        var harness = new PluginHarness();
        harness.Server.Drop(HttpMethod.Post, GitHubSamples.TokenPath);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.ProviderUnavailable, result.Failure);
    }

    /// <summary>GitHub refusing the token on the user read (401 Bad credentials) is an invalid token.</summary>
    [Fact]
    public async Task CompleteAsync_UserReadUnauthorized_IsInvalidToken()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.TokenAnswer);
        harness.Server.Reply(HttpMethod.Get, GitHubSamples.UserPath, HttpStatusCode.Unauthorized, GitHubSamples.BadCredentialsAnswer);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.InvalidToken, result.Failure);
    }

    /// <summary>A user answer without an id gives no identity the host may use.</summary>
    [Fact]
    public async Task CompleteAsync_UserWithoutId_IsIdentityIncomplete()
    {
        var harness = new PluginHarness().SignsIn(user: """{"login":"octocat","name":"monalisa octocat"}""");

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.IdentityIncomplete, result.Failure);
    }

    /// <summary>A callback that carries an error (the person declined) is access denied, and GitHub is not called.</summary>
    [Fact]
    public async Task CompleteAsync_CallbackWithError_IsAccessDenied()
    {
        var harness = new PluginHarness();

        var result = await harness.Plugin().CompleteAsync(
            GitHubSamples.Callback(new Dictionary<string, string> { ["error"] = "access_denied" }), CancellationToken.None);

        Assert.Equal(SignInFailureReason.AccessDenied, result.Failure);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Without a client secret the plugin answers not configured and calls nobody.</summary>
    [Fact]
    public async Task CompleteAsync_WithoutSecret_IsNotConfigured()
    {
        var harness = new PluginHarness().With("client_secret", null);

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.Equal(SignInFailureReason.NotConfigured, result.Failure);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The endpoints a test sets are the only hosts the plugin calls.</summary>
    [Fact]
    public async Task CompleteAsync_CustomEndpoints_AreTheOnlyHostsCalled()
    {
        var harness = new PluginHarness
        {
            Endpoints = new GitHubEndpoints(
                new Uri("https://github.test/login/oauth/authorize"),
                new Uri("https://github.test/login/oauth/access_token"),
                new Uri("https://api.github.test/")),
        }.SignsIn();

        var result = await harness.Plugin().CompleteAsync(GitHubSamples.Callback(), CancellationToken.None);

        Assert.NotNull(result.Identity);
        Assert.All(harness.Server.Requests, r => Assert.EndsWith(".test", r.Host, StringComparison.Ordinal));
    }
}
