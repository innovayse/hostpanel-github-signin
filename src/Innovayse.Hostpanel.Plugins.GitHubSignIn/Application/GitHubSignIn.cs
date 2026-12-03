using Hostpanel.Sdk.Plugins.SignIn;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Enums;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Application;

/// <summary>
/// Completes one sign-in after the host has checked and consumed its state: exchanges the code (with the PKCE
/// verifier), reads the user and the email list, and answers the verified identity or the reason it failed. The access
/// token is used for these two reads only and then dropped. Every GitHub failure is mapped to a
/// <see cref="SignInFailureReason"/> here, and only its kind and HTTP status are logged.
/// </summary>
public sealed class GitHubSignIn
{
    /// <summary>The callback parameter in which GitHub reports a refused or failed authorization.</summary>
    private const string ErrorParameter = "error";

    /// <summary>The GitHub calls.</summary>
    private readonly IGitHubApi _api;

    /// <summary>Structured logger.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="GitHubSignIn"/> class.</summary>
    /// <param name="api">The GitHub calls.</param>
    /// <param name="logger">Structured logger.</param>
    public GitHubSignIn(IGitHubApi api, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(logger);
        _api = api;
        _logger = logger;
    }

    /// <summary>Completes the sign-in.</summary>
    /// <param name="context">The callback values and the attempt's stored secrets.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The verified identity or the reason it could not be verified.</returns>
    public async Task<SignInResult> CompleteAsync(SignInCallbackContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Parameters.ContainsKey(ErrorParameter))
        {
            _logger.LogInformation("GitHub sign-in was declined or failed at GitHub.");
            return SignInResult.Failed(SignInFailureReason.AccessDenied);
        }

        if (string.IsNullOrWhiteSpace(context.Code) || string.IsNullOrWhiteSpace(context.CodeVerifier))
        {
            return SignInResult.Failed(SignInFailureReason.InvalidToken);
        }

        GitHubAccount account;
        IReadOnlyList<GitHubEmail>? emails;
        try
        {
            var token = await _api.ExchangeCodeAsync(context.Code, context.CodeVerifier, context.RedirectUri, ct);
            account = await _api.GetUserAsync(token, ct);
            emails = await ReadEmailsAsync(token, ct);
        }
        catch (GitHubApiException ex)
        {
            _logger.LogWarning(
                "GitHub sign-in failed at {Operation}: {Kind} (HTTP status {Status}).", ex.Operation, ex.Kind, ex.HttpStatus);
            return SignInResult.Failed(ReasonOf(ex.Kind));
        }

        var identity = GitHubIdentity.From(account, emails);
        if (identity is null)
        {
            _logger.LogWarning("GitHub sign-in failed: GitHub gave no user id.");
            return SignInResult.Failed(SignInFailureReason.IdentityIncomplete);
        }

        return SignInResult.Succeeded(identity);
    }

    /// <summary>Maps a GitHub failure to the reason the host understands.</summary>
    /// <param name="kind">The failure kind.</param>
    /// <returns>The reason.</returns>
    private static SignInFailureReason ReasonOf(GitHubFailureKind kind)
    {
        return kind switch
        {
            GitHubFailureKind.Unauthorized => SignInFailureReason.InvalidToken,
            GitHubFailureKind.ClientRejected => SignInFailureReason.NotConfigured,
            _ => SignInFailureReason.ProviderUnavailable,
        };
    }

    /// <summary>
    /// Reads the email list. A refusal of that one resource (for example the person removed the <c>user:email</c>
    /// scope) is not a failed sign-in: the identity is answered without an email, and the host then never matches
    /// a client by email.
    /// </summary>
    /// <param name="token">The access token.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The list, or <see langword="null"/> when GitHub refused it.</returns>
    /// <exception cref="GitHubApiException">Any other failure.</exception>
    private async Task<IReadOnlyList<GitHubEmail>?> ReadEmailsAsync(GitHubAccessToken token, CancellationToken ct)
    {
        try
        {
            return await _api.GetEmailsAsync(token, ct);
        }
        catch (GitHubApiException ex) when (ex.Kind == GitHubFailureKind.Forbidden)
        {
            _logger.LogInformation("GitHub did not give the email list (HTTP status {Status}); signing in without an email.", ex.HttpStatus);
            return null;
        }
    }
}
