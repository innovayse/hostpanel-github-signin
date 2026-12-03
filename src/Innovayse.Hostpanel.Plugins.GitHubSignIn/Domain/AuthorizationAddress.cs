using System.Text;
using Hostpanel.Sdk.Plugins.SignIn;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

/// <summary>
/// Builds GitHub's authorization address for one attempt: the OAuth App's client id, the host's callback address, the
/// scopes, the host's state and its PKCE S256 challenge. GitHub has no OpenID Connect, so no nonce is sent.
/// </summary>
public static class AuthorizationAddress
{
    /// <summary>The scopes asked for: the profile (read only) and the email addresses.</summary>
    public const string Scope = "read:user user:email";

    /// <summary>Builds the address.</summary>
    /// <param name="authorizeEndpoint">GitHub's authorization endpoint.</param>
    /// <param name="clientId">The OAuth App's client id.</param>
    /// <param name="allowSignup">Whether GitHub offers to create an account on its page.</param>
    /// <param name="context">The values the host generated for this attempt.</param>
    /// <returns>The absolute address with every parameter in its query.</returns>
    public static Uri Build(Uri authorizeEndpoint, string clientId, bool allowSignup, SignInChallengeContext context)
    {
        ArgumentNullException.ThrowIfNull(authorizeEndpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentNullException.ThrowIfNull(context);

        var query = new StringBuilder();
        Append(query, "client_id", clientId);
        Append(query, "redirect_uri", context.RedirectUri.AbsoluteUri);
        Append(query, "scope", Scope);
        Append(query, "state", context.State);
        Append(query, "code_challenge", context.CodeChallenge);
        Append(query, "code_challenge_method", SignInChallengeContext.CodeChallengeMethod);
        Append(query, "allow_signup", allowSignup ? "true" : "false");

        var builder = new UriBuilder(authorizeEndpoint) { Query = query.ToString() };
        return builder.Uri;
    }

    /// <summary>Appends one escaped parameter.</summary>
    /// <param name="query">The query built so far.</param>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value, escaped here.</param>
    private static void Append(StringBuilder query, string name, string value)
    {
        if (query.Length > 0)
        {
            query.Append('&');
        }

        query.Append(name).Append('=').Append(Uri.EscapeDataString(value));
    }
}
