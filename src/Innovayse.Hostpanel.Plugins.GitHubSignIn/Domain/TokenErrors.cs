namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

/// <summary>
/// The <c>error</c> values GitHub's token endpoint answers (with HTTP 200) that mean the OAuth App itself is set up wrong,
/// as opposed to a code that was wrong, used or expired.
/// </summary>
public static class TokenErrors
{
    /// <summary>The client id or secret is wrong.</summary>
    public const string IncorrectClientCredentials = "incorrect_client_credentials";

    /// <summary>The callback address does not match the one registered for the OAuth App.</summary>
    public const string RedirectUriMismatch = "redirect_uri_mismatch";

    /// <summary>Tells whether an error names a configuration problem of the OAuth App.</summary>
    /// <param name="error">The <c>error</c> value.</param>
    /// <returns><see langword="true"/> for a wrong client credential or callback address.</returns>
    public static bool IsClientConfiguration(string error)
    {
        return error is IncorrectClientCredentials or RedirectUriMismatch;
    }
}
