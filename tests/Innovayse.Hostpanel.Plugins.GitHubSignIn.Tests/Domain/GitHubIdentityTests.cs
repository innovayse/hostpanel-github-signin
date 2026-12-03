using Hostpanel.Sdk.Plugins.SignIn;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Domain;

/// <summary>The rules that turn a GitHub user and email list into the identity the host links.</summary>
public sealed class GitHubIdentityTests
{
    /// <summary>The subject is the numeric id as invariant text.</summary>
    [Fact]
    public void From_UsesTheNumericIdAsSubject()
    {
        var identity = GitHubIdentity.From(new GitHubAccount(583231, "The Octocat"), null)!;

        Assert.Equal("583231", identity.Subject);
        Assert.Null(identity.Email);
        Assert.False(identity.EmailVerified);
    }

    /// <summary>A missing or non-positive id gives no identity.</summary>
    /// <param name="id">The id.</param>
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void From_WithoutAUsableId_IsNull(long id)
    {
        Assert.Null(GitHubIdentity.From(new GitHubAccount(id, null), null));
    }

    /// <summary>Only an entry that is both primary and verified is taken.</summary>
    [Fact]
    public void VerifiedPrimary_IgnoresUnverifiedPrimaryAndVerifiedSecondary()
    {
        var emails = new[]
        {
            new GitHubEmail("primary@example.com", Primary: true, Verified: false),
            new GitHubEmail("secondary@example.com", Primary: false, Verified: true),
        };

        Assert.Null(GitHubIdentity.VerifiedPrimary(emails));
    }

    /// <summary>The primary verified entry is taken wherever it is in the list.</summary>
    [Fact]
    public void VerifiedPrimary_FindsThePrimaryVerifiedEntry()
    {
        var emails = new[]
        {
            new GitHubEmail("other@example.com", Primary: false, Verified: true),
            new GitHubEmail("main@example.com", Primary: true, Verified: true),
        };

        Assert.Equal("main@example.com", GitHubIdentity.VerifiedPrimary(emails));
    }

    /// <summary>An address longer than the host stores is not passed on.</summary>
    [Fact]
    public void VerifiedPrimary_TooLongAddress_IsNull()
    {
        var address = new string('a', SignInLimits.MaxEmailLength) + "@example.com";

        Assert.Null(GitHubIdentity.VerifiedPrimary([new GitHubEmail(address, true, true)]));
    }

    /// <summary>The display name goes whole into the given name, trimmed and cut to the stored length; blank is none.</summary>
    [Fact]
    public void From_DisplayName_IsTrimmedAndCut()
    {
        var longName = new string('n', SignInLimits.MaxNameLength + 20);

        Assert.Equal("Mona Lisa", GitHubIdentity.From(new GitHubAccount(1, "  Mona Lisa "), null)!.GivenName);
        Assert.Equal(SignInLimits.MaxNameLength, GitHubIdentity.From(new GitHubAccount(1, longName), null)!.GivenName!.Length);
        Assert.Null(GitHubIdentity.From(new GitHubAccount(1, "   "), null)!.GivenName);
        Assert.Null(GitHubIdentity.From(new GitHubAccount(1, "Mona Lisa"), null)!.FamilyName);
    }
}
