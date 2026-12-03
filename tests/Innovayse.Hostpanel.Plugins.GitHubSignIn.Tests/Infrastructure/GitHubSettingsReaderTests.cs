using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Infrastructure;

/// <summary>The settings reader.</summary>
public sealed class GitHubSettingsReaderTests
{
    /// <summary>Builds a reader over the given settings.</summary>
    /// <param name="settings">The settings by key without the prefix.</param>
    /// <returns>The reader.</returns>
    private static GitHubSettingsReader Reader(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>("integration:github-signin:" + s.Key, s.Value)))
            .Build();
        return new GitHubSettingsReader(configuration);
    }

    /// <summary>Values are trimmed and sign-up is on by default.</summary>
    [Fact]
    public void ReadClient_TrimsAndDefaultsSignupOn()
    {
        var options = Reader(new() { ["client_id"] = " id ", ["client_secret"] = " secret " }).ReadClient();

        Assert.Equal("id", options.ClientId);
        Assert.Equal("secret", options.ClientSecret);
        Assert.True(options.AllowSignup);
    }

    /// <summary>A switch that is not true or false is refused, naming the key.</summary>
    [Fact]
    public void ReadClient_BadSwitch_Throws()
    {
        var reader = Reader(new() { ["client_id"] = "id", ["client_secret"] = "secret", ["allow_signup"] = "maybe" });

        var exception = Assert.Throws<InvalidOperationException>(() => reader.ReadClient());

        Assert.Contains("allow_signup", exception.Message, StringComparison.Ordinal);
        Assert.False(reader.IsConfigured());
    }

    /// <summary>A client id with a space is refused.</summary>
    [Fact]
    public void ReadClient_ClientIdWithSpace_Throws()
    {
        var reader = Reader(new() { ["client_id"] = "a b", ["client_secret"] = "secret" });

        Assert.Throws<InvalidOperationException>(() => reader.ReadClient());
    }

    /// <summary>A test endpoint must be https, so no test seam can send a secret over plain HTTP.</summary>
    [Fact]
    public void Endpoints_RefusePlainHttp()
    {
        Assert.Throws<ArgumentException>(() => new GitHubEndpoints(
            new Uri("http://github.test/a"), new Uri("https://github.test/t"), new Uri("https://api.github.test/")));
    }
}
