using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Application.Interfaces;

/// <summary>The calls the plugin makes to GitHub. Every failure is a <see cref="GitHubApiException"/>.</summary>
public interface IGitHubApi
{
    /// <summary>Exchanges an authorization code for an access token.</summary>
    /// <param name="code">The authorization code from the callback.</param>
    /// <param name="codeVerifier">The attempt's PKCE verifier.</param>
    /// <param name="redirectUri">The callback address the authorization used.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The access token.</returns>
    /// <exception cref="GitHubApiException">GitHub refused the code or the app, or could not be reached.</exception>
    Task<GitHubAccessToken> ExchangeCodeAsync(string code, string codeVerifier, Uri redirectUri, CancellationToken ct);

    /// <summary>Reads the authenticated user.</summary>
    /// <param name="token">The access token.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user.</returns>
    /// <exception cref="GitHubApiException">The call failed.</exception>
    Task<GitHubAccount> GetUserAsync(GitHubAccessToken token, CancellationToken ct);

    /// <summary>Reads the authenticated user's email addresses.</summary>
    /// <param name="token">The access token.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The addresses.</returns>
    /// <exception cref="GitHubApiException">The call failed.</exception>
    Task<IReadOnlyList<GitHubEmail>> GetEmailsAsync(GitHubAccessToken token, CancellationToken ct);
}
