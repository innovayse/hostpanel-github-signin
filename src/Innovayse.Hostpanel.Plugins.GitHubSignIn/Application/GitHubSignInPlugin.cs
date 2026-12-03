using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.SignIn;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Application;

/// <summary>
/// Sign in with GitHub (OAuth 2.0 authorization code flow with PKCE; GitHub has no OpenID Connect). The host owns the
/// flow around it: the state, the PKCE verifier, single use of the callback and every rule of mapping, linking,
/// creating and unlinking clients. This plugin only builds the authorization address
/// (<see cref="CreateChallengeAsync"/>) and, once the host has consumed the state, exchanges the code and answers the
/// verified identity (<see cref="CompleteAsync"/>): the numeric GitHub user id as the subject and only the primary,
/// verified email. Configured from the admin Integrations page through the <c>integration:github-signin:*</c>
/// settings; the client secret is a secret setting, stored encrypted by the host.
/// </summary>
public sealed class GitHubSignInPlugin : ISignInPlugin
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "github-signin";

    /// <summary>The provider key the host stores with every linked identity; never changed.</summary>
    public const string GitHubProviderKey = "github";

    /// <summary>Reads the settings.</summary>
    private readonly GitHubSettingsReader _settings;

    /// <summary>Structured logger.</summary>
    private readonly ILogger<GitHubSignInPlugin> _logger;

    /// <summary>HTTP client used for every call to GitHub.</summary>
    private readonly HttpClient _http;

    /// <summary>Where GitHub lives.</summary>
    private readonly GitHubEndpoints _endpoints;

    /// <summary>The clock the request deadlines run on.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes the plugin; called by the plugin activator through its public constructor.</summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClientFactory">Factory for the outbound HTTP client.</param>
    public GitHubSignInPlugin(
        IConfiguration configuration,
        ILogger<GitHubSignInPlugin> logger,
        IHttpClientFactory httpClientFactory)
        : this(configuration, logger, httpClientFactory.CreateClient(PluginId), GitHubEndpoints.Default, TimeProvider.System)
    {
    }

    /// <summary>
    /// Test seam: initializes the plugin with an explicit HTTP client, endpoints and clock. Internal, so the activator
    /// only ever sees the factory constructor and production always talks to GitHub's own endpoints.
    /// </summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClient">HTTP client used for GitHub calls.</param>
    /// <param name="endpoints">Where GitHub lives.</param>
    /// <param name="time">The clock the request deadlines run on.</param>
    internal GitHubSignInPlugin(
        IConfiguration configuration,
        ILogger<GitHubSignInPlugin> logger,
        HttpClient httpClient,
        GitHubEndpoints endpoints,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(time);

        _settings = new GitHubSettingsReader(configuration);
        _logger = logger;
        _http = httpClient;
        _endpoints = endpoints;
        _time = time;
    }

    /// <inheritdoc/>
    public string ProviderKey => GitHubProviderKey;

    /// <inheritdoc/>
    public bool IsConfigured => _settings.IsConfigured();

    /// <inheritdoc/>
    /// <remarks>Contacts nobody. GitHub takes no nonce and no email hint, so neither is sent.</remarks>
    /// <exception cref="InvalidOperationException">The client id or secret is not set; the message names no value.</exception>
    public Task<SignInChallenge> CreateChallengeAsync(SignInChallengeContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var options = _settings.ReadClient();
        var address = AuthorizationAddress.Build(_endpoints.Authorize, options.ClientId, options.AllowSignup, context);
        return Task.FromResult(new SignInChallenge(address, SignInResponseMode.Query));
    }

    /// <inheritdoc/>
    public async Task<SignInResult> CompleteAsync(SignInCallbackContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);

        GitHubClientOptions options;
        try
        {
            options = _settings.ReadClient();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("GitHub sign-in is not configured: {Reason}", ex.Message);
            return SignInResult.Failed(SignInFailureReason.NotConfigured);
        }

        var client = new GitHubApiClient(_http, new PluginHttp(_time), options, _endpoints);
        return await new GitHubSignIn(client, _logger).CompleteAsync(context, ct);
    }
}
