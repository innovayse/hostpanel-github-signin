namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;

/// <summary>
/// Where GitHub's OAuth endpoints and REST API live, and the limits of a call to them. Production always uses
/// <see cref="Default"/>; another set is only ever built by the tests, through the plugin's internal constructor.
/// </summary>
public sealed class GitHubEndpoints
{
    /// <summary>The REST API version every API call asks for.</summary>
    public const string ApiVersion = "2022-11-28";

    /// <summary>The media type GitHub's REST API answers in.</summary>
    public const string ApiMediaType = "application/vnd.github+json";

    /// <summary>The <c>User-Agent</c> GitHub requires on every API call.</summary>
    public const string UserAgent = "Innovayse-Hostpanel-GitHubSignIn";

    /// <summary>The largest answer read, in bytes.</summary>
    public const int MaxAnswerBytes = 64 * 1024;

    /// <summary>How long one call may take.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    /// <summary>Initializes a new instance of the <see cref="GitHubEndpoints"/> class.</summary>
    /// <param name="authorize">The authorization endpoint the browser is sent to.</param>
    /// <param name="token">The endpoint the code is exchanged at.</param>
    /// <param name="api">The base address of the REST API, ending in a slash.</param>
    /// <exception cref="ArgumentException">An address is not absolute https.</exception>
    public GitHubEndpoints(Uri authorize, Uri token, Uri api)
    {
        Authorize = RequireHttps(authorize, nameof(authorize));
        Token = RequireHttps(token, nameof(token));
        Api = RequireHttps(api, nameof(api));
    }

    /// <summary>Gets GitHub's own endpoints.</summary>
    public static GitHubEndpoints Default { get; } = new(
        new Uri("https://github.com/login/oauth/authorize"),
        new Uri("https://github.com/login/oauth/access_token"),
        new Uri("https://api.github.com/"));

    /// <summary>Gets the authorization endpoint.</summary>
    public Uri Authorize { get; }

    /// <summary>Gets the token endpoint.</summary>
    public Uri Token { get; }

    /// <summary>Gets the REST API base address.</summary>
    public Uri Api { get; }

    /// <summary>Gets the address of the authenticated user.</summary>
    public Uri User => new(Api, "user");

    /// <summary>Gets the address of the authenticated user's email addresses.</summary>
    public Uri UserEmails => new(Api, "user/emails");

    /// <summary>Checks that an address is absolute https.</summary>
    /// <param name="address">The address.</param>
    /// <param name="name">The parameter name, for the failure.</param>
    /// <returns>The address.</returns>
    /// <exception cref="ArgumentException">The address is not absolute https.</exception>
    private static Uri RequireHttps(Uri address, string name)
    {
        ArgumentNullException.ThrowIfNull(address, name);
        if (!address.IsAbsoluteUri || address.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("A GitHub endpoint must be an absolute https address.", name);
        }

        return address;
    }
}
