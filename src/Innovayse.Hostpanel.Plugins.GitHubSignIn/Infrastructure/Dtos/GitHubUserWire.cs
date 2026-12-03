using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Dtos;

/// <summary>The part of GitHub's authenticated user the plugin reads.</summary>
internal sealed class GitHubUserWire
{
    /// <summary>Gets or sets the numeric user id.</summary>
    [JsonPropertyName("id")]
    public long? Id { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
