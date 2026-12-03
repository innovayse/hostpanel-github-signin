using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Domain;

/// <summary>The authorization address builder.</summary>
public sealed class AuthorizationAddressTests
{
    /// <summary>The scope is escaped as one value with a space between the two scopes.</summary>
    [Fact]
    public void Build_EscapesTheScope()
    {
        var address = AuthorizationAddress.Build(
            new Uri("https://github.com/login/oauth/authorize"), GitHubSamples.ClientId, true, GitHubSamples.Challenge());

        Assert.Contains("scope=read%3Auser%20user%3Aemail", address.Query, StringComparison.Ordinal);
    }

    /// <summary>The email hint is never sent: GitHub's <c>login</c> takes a user name, not an email.</summary>
    [Fact]
    public void Build_SendsNoLoginHint()
    {
        var address = AuthorizationAddress.Build(
            new Uri("https://github.com/login/oauth/authorize"), GitHubSamples.ClientId, true, GitHubSamples.Challenge());

        Assert.DoesNotContain("person%40example.com", address.Query, StringComparison.Ordinal);
    }
}
