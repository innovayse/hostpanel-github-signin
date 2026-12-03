using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Dtos;

/// <summary>One entry of GitHub's list of the authenticated user's email addresses.</summary>
internal sealed class GitHubEmailWire
{
    /// <summary>Gets or sets the address.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; set; }

    /// <summary>Gets or sets whether it is the primary address.</summary>
    [JsonPropertyName("primary")]
    public bool Primary { get; set; }

    /// <summary>Gets or sets whether GitHub verified it.</summary>
    [JsonPropertyName("verified")]
    public bool Verified { get; set; }
}
