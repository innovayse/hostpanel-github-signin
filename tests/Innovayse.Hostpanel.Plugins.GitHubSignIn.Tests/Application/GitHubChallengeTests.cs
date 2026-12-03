using Hostpanel.Sdk.Plugins.SignIn;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Application;

/// <summary>The authorization address, the provider key and the configured switch of the plugin.</summary>
public sealed class GitHubChallengeTests
{
    /// <summary>Reads the query of an address into a dictionary.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The unescaped values by name.</returns>
    private static Dictionary<string, string> Query(Uri address)
    {
        return address.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]), StringComparer.Ordinal);
    }

    /// <summary>The address is GitHub's authorize endpoint with every parameter the flow needs, the state unchanged.</summary>
    [Fact]
    public async Task CreateChallengeAsync_BuildsTheAuthorizationAddress()
    {
        var harness = new PluginHarness();

        var challenge = await harness.Plugin().CreateChallengeAsync(GitHubSamples.Challenge(), CancellationToken.None);

        var address = challenge.AuthorizationUrl;
        Assert.Equal("https", address.Scheme);
        Assert.Equal("github.com", address.Host);
        Assert.Equal("/login/oauth/authorize", address.AbsolutePath);
        Assert.Equal(SignInResponseMode.Query, challenge.ResponseMode);

        var query = Query(address);
        Assert.Equal(GitHubSamples.ClientId, query["client_id"]);
        Assert.Equal(GitHubSamples.RedirectUri.AbsoluteUri, query["redirect_uri"]);
        Assert.Equal("read:user user:email", query["scope"]);
        Assert.Equal(GitHubSamples.State, query["state"]);
        Assert.Equal(GitHubSamples.CodeChallenge, query["code_challenge"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.Equal("true", query["allow_signup"]);
        Assert.False(query.ContainsKey("nonce"));
        Assert.False(query.ContainsKey("login"));
        Assert.DoesNotContain(GitHubSamples.ClientSecret, address.AbsoluteUri, StringComparison.Ordinal);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Turning sign-up off is passed to GitHub.</summary>
    [Fact]
    public async Task CreateChallengeAsync_SignupOff_SendsAllowSignupFalse()
    {
        var harness = new PluginHarness().With("allow_signup", "false");

        var challenge = await harness.Plugin().CreateChallengeAsync(GitHubSamples.Challenge(), CancellationToken.None);

        Assert.Equal("false", Query(challenge.AuthorizationUrl)["allow_signup"]);
    }

    /// <summary>A state with reserved characters is escaped and comes back unchanged.</summary>
    [Fact]
    public async Task CreateChallengeAsync_StateWithReservedCharacters_IsEscaped()
    {
        var context = GitHubSamples.Challenge() with { State = "a&b=c d+e/f" };

        var challenge = await new PluginHarness().Plugin().CreateChallengeAsync(context, CancellationToken.None);

        Assert.Equal("a&b=c d+e/f", Query(challenge.AuthorizationUrl)["state"]);
    }

    /// <summary>The provider key is the stable short name the callback address uses.</summary>
    [Fact]
    public void ProviderKey_IsGithub()
    {
        var key = new PluginHarness().Plugin().ProviderKey;

        Assert.Equal("github", key);
        Assert.Matches("^[a-z0-9-]+$", key);
        Assert.True(key.Length <= SignInLimits.MaxProviderKeyLength);
    }

    /// <summary>The plugin is configured only with both the client id and secret.</summary>
    /// <param name="clientId">The client id setting.</param>
    /// <param name="clientSecret">The client secret setting.</param>
    /// <param name="expected">Whether the plugin counts as configured.</param>
    [Theory]
    [InlineData(GitHubSamples.ClientId, GitHubSamples.ClientSecret, true)]
    [InlineData(null, GitHubSamples.ClientSecret, false)]
    [InlineData(GitHubSamples.ClientId, null, false)]
    [InlineData(GitHubSamples.ClientId, "   ", false)]
    public void IsConfigured_RequiresIdAndSecret(string? clientId, string? clientSecret, bool expected)
    {
        var harness = new PluginHarness().With("client_id", clientId).With("client_secret", clientSecret);

        Assert.Equal(expected, harness.Plugin().IsConfigured);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>An unconfigured plugin refuses to build a challenge, without naming any value.</summary>
    [Fact]
    public async Task CreateChallengeAsync_NotConfigured_Throws()
    {
        var harness = new PluginHarness().With("client_id", null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => harness.Plugin().CreateChallengeAsync(GitHubSamples.Challenge(), CancellationToken.None));
    }
}
