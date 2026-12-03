using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

/// <summary>
/// The OAuth access token GitHub issued for one sign-in. It lives only for the duration of one completion: it is never
/// stored, logged, thrown or returned. A class and not a record, and its <see cref="ToString"/> prints the mask, so no
/// generated or accidental print can show the value.
/// </summary>
public sealed class GitHubAccessToken
{
    /// <summary>Initializes a new instance of the <see cref="GitHubAccessToken"/> class.</summary>
    /// <param name="value">The token, not blank.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is blank.</exception>
    public GitHubAccessToken(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    /// <summary>Gets the token. Sent only as the bearer credential to the GitHub API.</summary>
    public string Value { get; }

    /// <summary>Prints the mask, never the token.</summary>
    /// <returns>The mask text.</returns>
    public override string ToString()
    {
        return SecretMask.Text;
    }
}
