using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Enums;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure;

/// <summary>
/// Calls GitHub: the OAuth token endpoint with the client id and secret, and the REST API with the access token as a
/// bearer credential, a <c>User-Agent</c> and <c>X-GitHub-Api-Version</c>. Every call goes only to the configured
/// endpoints, is bounded in time and size through <see cref="PluginHttp"/>, and fails with a
/// <see cref="GitHubApiException"/> whose message holds no secret, token, email or response body.
/// </summary>
internal sealed class GitHubApiClient : IGitHubApi
{
    /// <summary>The name of the code exchange in a failure.</summary>
    private const string ExchangeOperation = "exchange code";

    /// <summary>The name of the user read in a failure.</summary>
    private const string UserOperation = "read user";

    /// <summary>The name of the email read in a failure.</summary>
    private const string EmailsOperation = "read emails";

    /// <summary>The header that names the REST API version.</summary>
    private const string ApiVersionHeader = "X-GitHub-Api-Version";

    /// <summary>The header that tells how many API calls are left in the rate limit window.</summary>
    private const string RateLimitRemainingHeader = "x-ratelimit-remaining";

    /// <summary>The token type GitHub issues.</summary>
    private const string BearerTokenType = "bearer";

    /// <summary>HTTP client every call is sent on.</summary>
    private readonly HttpClient _http;

    /// <summary>The SDK helper every call is sent and read through.</summary>
    private readonly PluginHttp _pluginHttp;

    /// <summary>The OAuth App.</summary>
    private readonly GitHubClientOptions _options;

    /// <summary>Where GitHub lives.</summary>
    private readonly GitHubEndpoints _endpoints;

    /// <summary>Initializes a new instance of the <see cref="GitHubApiClient"/> class.</summary>
    /// <param name="http">HTTP client every call is sent on.</param>
    /// <param name="pluginHttp">The SDK helper every call is sent and read through.</param>
    /// <param name="options">The OAuth App.</param>
    /// <param name="endpoints">Where GitHub lives.</param>
    public GitHubApiClient(HttpClient http, PluginHttp pluginHttp, GitHubClientOptions options, GitHubEndpoints endpoints)
    {
        _http = http;
        _pluginHttp = pluginHttp;
        _options = options;
        _endpoints = endpoints;
    }

    /// <inheritdoc/>
    public async Task<GitHubAccessToken> ExchangeCodeAsync(string code, string codeVerifier, Uri redirectUri, CancellationToken ct)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("client_id", _options.ClientId),
            new("client_secret", _options.ClientSecret),
            new("code", code),
            new("redirect_uri", redirectUri.AbsoluteUri),
            new("code_verifier", codeVerifier),
        };
        var address = _endpoints.Token;
        using var request = new HttpRequestMessage(HttpMethod.Post, address) { Content = new FormUrlEncodedContent(form) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd(GitHubEndpoints.UserAgent);

        var answer = await SendAsync(request, address, ExchangeOperation, ct);
        var token = Read<GitHubTokenWire>(answer, ExchangeOperation);

        // GitHub answers a refused code with HTTP 200 and an error member, never with a 4xx.
        if (!string.IsNullOrEmpty(token.Error))
        {
            var kind = TokenErrors.IsClientConfiguration(token.Error) ? GitHubFailureKind.ClientRejected : GitHubFailureKind.Unauthorized;
            throw new GitHubApiException(ExchangeOperation, kind, (int)HttpStatusCode.OK);
        }

        if (string.IsNullOrWhiteSpace(token.AccessToken)
            || !string.Equals(token.TokenType, BearerTokenType, StringComparison.OrdinalIgnoreCase))
        {
            throw new GitHubApiException(ExchangeOperation, GitHubFailureKind.Unreadable, (int)HttpStatusCode.OK);
        }

        return new GitHubAccessToken(token.AccessToken);
    }

    /// <inheritdoc/>
    public async Task<GitHubAccount> GetUserAsync(GitHubAccessToken token, CancellationToken ct)
    {
        var address = _endpoints.User;
        using var request = ApiRequest(address, token);
        var answer = await SendAsync(request, address, UserOperation, ct);
        var user = Read<GitHubUserWire>(answer, UserOperation);
        return new GitHubAccount(user.Id ?? 0, user.Name);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<GitHubEmail>> GetEmailsAsync(GitHubAccessToken token, CancellationToken ct)
    {
        var address = _endpoints.UserEmails;
        using var request = ApiRequest(address, token);
        var answer = await SendAsync(request, address, EmailsOperation, ct);
        var entries = Read<List<GitHubEmailWire>>(answer, EmailsOperation);
        return entries
            .Where(e => !string.IsNullOrWhiteSpace(e.Email))
            .Select(e => new GitHubEmail(e.Email ?? string.Empty, e.Primary, e.Verified))
            .ToList();
    }

    /// <summary>Builds an authenticated REST API request.</summary>
    /// <param name="address">The address.</param>
    /// <param name="token">The access token.</param>
    /// <returns>The request; the caller disposes it.</returns>
    private static HttpRequestMessage ApiRequest(Uri address, GitHubAccessToken token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(GitHubEndpoints.ApiMediaType));
        request.Headers.UserAgent.ParseAdd(GitHubEndpoints.UserAgent);
        request.Headers.Add(ApiVersionHeader, GitHubEndpoints.ApiVersion);
        return request;
    }

    /// <summary>Parses a success answer.</summary>
    /// <typeparam name="T">The wire type.</typeparam>
    /// <param name="answer">The answer body.</param>
    /// <param name="operation">The operation, for a failure.</param>
    /// <returns>The parsed document.</returns>
    /// <exception cref="GitHubApiException">The body is not the expected JSON document.</exception>
    private static T Read<T>(byte[] answer, string operation)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(answer)
                ?? throw new GitHubApiException(operation, GitHubFailureKind.Unreadable, (int)HttpStatusCode.OK);
        }
        catch (JsonException)
        {
            throw new GitHubApiException(operation, GitHubFailureKind.Unreadable, (int)HttpStatusCode.OK);
        }
    }

    /// <summary>Tells why a failure status failed.</summary>
    /// <param name="response">The answer, not a success.</param>
    /// <returns>The kind of failure.</returns>
    private static GitHubFailureKind KindOf(HttpResponseMessage response)
    {
        var status = response.StatusCode;
        if (status == HttpStatusCode.Unauthorized)
        {
            return GitHubFailureKind.Unauthorized;
        }

        if ((status is HttpStatusCode.Forbidden or HttpStatusCode.NotFound) && !IsRateLimited(response))
        {
            return GitHubFailureKind.Forbidden;
        }

        return GitHubFailureKind.Unavailable;
    }

    /// <summary>Tells whether GitHub refused the call because the rate limit is spent.</summary>
    /// <param name="response">The answer.</param>
    /// <returns><see langword="true"/> when the remaining count is zero.</returns>
    private static bool IsRateLimited(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues(RateLimitRemainingHeader, out var values)
            && values.Any(v => v.Trim() == "0");
    }

    /// <summary>Sends a request and reads the success answer.</summary>
    /// <param name="request">The request.</param>
    /// <param name="address">The address the request was built for.</param>
    /// <param name="operation">The operation, for a failure.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The body of a success answer.</returns>
    /// <exception cref="GitHubApiException">The call failed; see <see cref="GitHubFailureKind"/>.</exception>
    private async Task<byte[]> SendAsync(HttpRequestMessage request, Uri address, string operation, CancellationToken ct)
    {
        try
        {
            using var response = await _pluginHttp.SendAsync(_http, request, GitHubEndpoints.Timeout, ct);
            PluginHttp.EnsureFinalHost(response, address);
            if (!response.IsSuccessStatusCode)
            {
                throw new GitHubApiException(operation, KindOf(response), (int)response.StatusCode);
            }

            return await _pluginHttp.ReadBoundedAsync(response, GitHubEndpoints.MaxAnswerBytes, GitHubEndpoints.Timeout, ct);
        }
        catch (PluginHttpException)
        {
            // A timeout, a dropped connection, an answer too large or from another host: nothing usable came back.
            throw new GitHubApiException(operation, GitHubFailureKind.Unavailable);
        }
    }
}
