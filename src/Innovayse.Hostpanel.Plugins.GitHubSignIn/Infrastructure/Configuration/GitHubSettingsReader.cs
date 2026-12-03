using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Configuration;

/// <summary>
/// Reads and checks the plugin settings. A setting that is missing or malformed is an
/// <see cref="InvalidOperationException"/> whose message names the setting and never its value.
/// </summary>
public sealed class GitHubSettingsReader
{
    /// <summary>The plugin id, the middle segment of every key.</summary>
    private const string PluginId = "github-signin";

    /// <summary>The configuration the host gave the plugin.</summary>
    private readonly IConfiguration _configuration;

    /// <summary>Initializes a new instance of the <see cref="GitHubSettingsReader"/> class.</summary>
    /// <param name="configuration">The configuration the host gave the plugin.</param>
    public GitHubSettingsReader(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _configuration = configuration;
    }

    /// <summary>Tells whether the client id and secret are set, without contacting GitHub.</summary>
    /// <returns><see langword="true"/> when both are set and the switch is readable.</returns>
    public bool IsConfigured()
    {
        try
        {
            ReadClient();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Reads the OAuth App.</summary>
    /// <returns>The client options.</returns>
    /// <exception cref="InvalidOperationException">A setting is missing or malformed.</exception>
    public GitHubClientOptions ReadClient()
    {
        var clientId = Read(GitHubConfigKeys.ClientId);
        if (clientId is null || clientId.Any(char.IsWhiteSpace))
        {
            throw Invalid("The client id is missing or holds a space.");
        }

        var clientSecret = Read(GitHubConfigKeys.ClientSecret);
        if (clientSecret is null)
        {
            throw Invalid("The client secret is missing.");
        }

        return new GitHubClientOptions(clientId, clientSecret, ReadSwitch(GitHubConfigKeys.AllowSignup, defaultValue: true));
    }

    /// <summary>Builds the failure of a setting.</summary>
    /// <param name="message">What is wrong, without the value.</param>
    /// <returns>The exception.</returns>
    private static InvalidOperationException Invalid(string message)
    {
        return new InvalidOperationException("GitHub sign-in: " + message);
    }

    /// <summary>Reads an on/off setting stored as <c>true</c> or <c>false</c>.</summary>
    /// <param name="key">The key.</param>
    /// <param name="defaultValue">The value when the setting is not set.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The setting holds something else.</exception>
    private bool ReadSwitch(string key, bool defaultValue)
    {
        var text = Read(key);
        if (text is null)
        {
            return defaultValue;
        }

        return bool.TryParse(text, out var value) ? value : throw Invalid($"The setting {key} is not true or false.");
    }

    /// <summary>Reads a setting, trimmed.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> when it is not set or blank.</returns>
    private string? Read(string key)
    {
        var value = _configuration[$"integration:{PluginId}:{key}"];
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
