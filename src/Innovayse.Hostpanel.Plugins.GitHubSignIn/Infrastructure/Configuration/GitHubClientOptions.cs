namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;

/// <summary>
/// The OAuth App the plugin signs in through. A class and not a record, so no generated <c>ToString</c> can ever print
/// the client secret.
/// </summary>
public sealed class GitHubClientOptions
{
    /// <summary>Initializes a new instance of the <see cref="GitHubClientOptions"/> class.</summary>
    /// <param name="clientId">The client id.</param>
    /// <param name="clientSecret">The client secret.</param>
    /// <param name="allowSignup">Whether GitHub offers to create an account on its page.</param>
    public GitHubClientOptions(string clientId, string clientSecret, bool allowSignup)
    {
        ClientId = clientId;
        ClientSecret = clientSecret;
        AllowSignup = allowSignup;
    }

    /// <summary>Gets the client id.</summary>
    public string ClientId { get; }

    /// <summary>Gets the client secret. Sent only in the token request; never logged, thrown or returned.</summary>
    public string ClientSecret { get; }

    /// <summary>Gets a value indicating whether GitHub offers to create an account on its page.</summary>
    public bool AllowSignup { get; }
}
