using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Infrastructure.Dtos;

/// <summary>GitHub's token endpoint answer: a token, or an error, both with HTTP 200.</summary>
internal sealed class GitHubTokenWire
{
    /// <summary>Gets or sets the access token.</summary>
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    /// <summary>Gets or sets the token type, <c>bearer</c>.</summary>
    [JsonPropertyName("token_type")]
    public string? TokenType { get; set; }

    /// <summary>Gets or sets the error code, such as <c>bad_verification_code</c>.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}
