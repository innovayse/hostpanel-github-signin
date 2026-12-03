namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Enums;

/// <summary>Why a call to GitHub did not succeed. Values start at 1 and are only ever appended.</summary>
public enum GitHubFailureKind
{
    /// <summary>GitHub could not be reached, timed out, rate limited the call or answered a server error.</summary>
    Unavailable = 1,

    /// <summary>GitHub refused the authorization code or the access token (an <c>error</c> in the token answer, or HTTP 401).</summary>
    Unauthorized = 2,

    /// <summary>GitHub refused the resource for this token (HTTP 403 or 404 without a rate limit), for example a missing scope.</summary>
    Forbidden = 3,

    /// <summary>GitHub answered, but not with the JSON document the plugin expects.</summary>
    Unreadable = 4,

    /// <summary>GitHub refused the OAuth App itself: a wrong client id or secret, or a callback address it does not know.</summary>
    ClientRejected = 5,
}
