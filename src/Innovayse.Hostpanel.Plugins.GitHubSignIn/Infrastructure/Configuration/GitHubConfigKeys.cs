namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;

/// <summary>The keys of the settings declared in <c>plugin.json</c>, read as <c>integration:github-signin:{key}</c>.</summary>
public static class GitHubConfigKeys
{
    /// <summary>The OAuth App's client id.</summary>
    public const string ClientId = "client_id";

    /// <summary>The OAuth App's client secret, a secret setting.</summary>
    public const string ClientSecret = "client_secret";

    /// <summary>Whether GitHub offers to create an account on its sign-in page.</summary>
    public const string AllowSignup = "allow_signup";

    /// <summary>Gets every key the code reads.</summary>
    public static IReadOnlyList<string> All { get; } = [ClientId, ClientSecret, AllowSignup];
}
