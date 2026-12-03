using System.Net;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Application;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Support;

/// <summary>
/// The plugin wired to the stub GitHub server and a capturing logger. The settings are valid by default; a test
/// overrides one with <see cref="With"/>.
/// </summary>
internal sealed class PluginHarness
{
    /// <summary>The settings, by key without the <c>integration:github-signin:</c> prefix.</summary>
    private readonly Dictionary<string, string?> _settings = new()
    {
        ["client_id"] = GitHubSamples.ClientId,
        ["client_secret"] = GitHubSamples.ClientSecret,
    };

    /// <summary>Gets the stub GitHub server.</summary>
    public StubHttpServer Server { get; } = new();

    /// <summary>Gets the logger the plugin writes to.</summary>
    public CapturingLogger<GitHubSignInPlugin> Logger { get; } = new();

    /// <summary>Gets or sets the endpoints the plugin talks to; GitHub's own by default.</summary>
    public GitHubEndpoints Endpoints { get; set; } = GitHubEndpoints.Default;

    /// <summary>Changes one setting.</summary>
    /// <param name="key">The setting key.</param>
    /// <param name="value">The value, or <see langword="null"/> to remove it.</param>
    /// <returns>This harness.</returns>
    public PluginHarness With(string key, string? value)
    {
        _settings[key] = value;
        return this;
    }

    /// <summary>Sets up a whole successful sign-in with the given user and email answers.</summary>
    /// <param name="user">The user answer.</param>
    /// <param name="emails">The email list answer.</param>
    /// <returns>This harness.</returns>
    public PluginHarness SignsIn(string user = GitHubSamples.UserAnswer, string emails = GitHubSamples.EmailsAnswer)
    {
        Server.Reply(HttpMethod.Post, GitHubSamples.TokenPath, HttpStatusCode.OK, GitHubSamples.TokenAnswer);
        Server.Reply(HttpMethod.Get, GitHubSamples.UserPath, HttpStatusCode.OK, user);
        Server.Reply(HttpMethod.Get, GitHubSamples.EmailsPath, HttpStatusCode.OK, emails);
        return this;
    }

    /// <summary>Builds the plugin on the current settings.</summary>
    /// <returns>The plugin.</returns>
    public GitHubSignInPlugin Plugin()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(_settings.Select(s => new KeyValuePair<string, string?>("integration:github-signin:" + s.Key, s.Value)))
            .Build();
        return new GitHubSignInPlugin(configuration, Logger, new HttpClient(Server), Endpoints, TimeProvider.System);
    }
}
