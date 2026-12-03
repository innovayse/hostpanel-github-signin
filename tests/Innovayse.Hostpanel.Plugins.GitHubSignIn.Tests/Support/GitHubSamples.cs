using Hostpanel.Sdk.Plugins.SignIn;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Tests.Support;

/// <summary>
/// Canned values and answers, taken from the examples in GitHub's documentation ("Authorizing OAuth apps", "Get the
/// authenticated user", "List email addresses for the authenticated user"). None is a real credential.
/// </summary>
internal static class GitHubSamples
{
    /// <summary>A client id in the documented shape.</summary>
    public const string ClientId = "Iv1.8a61f9b3a7aba766";

    /// <summary>A client secret; it must never appear in a log, an exception or a printed value.</summary>
    public const string ClientSecret = "sample-client-secret-7c1f3e9a5b2d4c6e8f0a1b3c5d7e9f1a";

    /// <summary>The access token of the documentation's token answer; it must never appear outside the API calls.</summary>
    public const string AccessToken = "gho_16C7e42F292c6912E7710c838347Ae178B4a";

    /// <summary>An authorization code.</summary>
    public const string Code = "sample-code-0f1e2d3c4b5a";

    /// <summary>A PKCE verifier.</summary>
    public const string CodeVerifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";

    /// <summary>The PKCE challenge of <see cref="CodeVerifier"/>.</summary>
    public const string CodeChallenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";

    /// <summary>A state value.</summary>
    public const string State = "state-9a8b7c6d5e4f";

    /// <summary>The token endpoint path.</summary>
    public const string TokenPath = "/login/oauth/access_token";

    /// <summary>The authenticated user path.</summary>
    public const string UserPath = "/user";

    /// <summary>The email list path.</summary>
    public const string EmailsPath = "/user/emails";

    /// <summary>The token answer of the documentation (JSON form).</summary>
    public const string TokenAnswer = """{"access_token":"gho_16C7e42F292c6912E7710c838347Ae178B4a","scope":"repo,gist","token_type":"bearer"}""";

    /// <summary>The token endpoint's answer to a wrong, used or expired code: HTTP 200 with an error.</summary>
    public const string BadCodeAnswer = """{"error":"bad_verification_code","error_description":"The code passed is incorrect or expired.","error_uri":"https://docs.github.com/apps/managing-oauth-apps/troubleshooting-oauth-app-access-token-request-errors/#bad-verification-code"}""";

    /// <summary>The token endpoint's answer to a wrong client id or secret.</summary>
    public const string BadClientAnswer = """{"error":"incorrect_client_credentials","error_description":"The client_id and/or client_secret passed are incorrect.","error_uri":"https://docs.github.com/apps/managing-oauth-apps/troubleshooting-oauth-app-access-token-request-errors/#incorrect-client-credentials"}""";

    /// <summary>The authenticated user of the documentation (shortened); its public email differs from the verified one on purpose.</summary>
    public const string UserAnswer = """{"login":"octocat","id":1,"node_id":"MDQ6VXNlcjE=","avatar_url":"https://github.com/images/error/octocat_happy.gif","type":"User","site_admin":false,"name":"monalisa octocat","company":"GitHub","blog":"https://github.com/blog","location":"San Francisco","email":"public-profile@example.com","bio":"There once was...","public_repos":2,"followers":20,"following":0,"created_at":"2008-01-14T04:33:35Z","updated_at":"2008-01-14T04:33:35Z"}""";

    /// <summary>The same user after renaming the login: the id stays.</summary>
    public const string RenamedUserAnswer = """{"login":"octocat-renamed","id":1,"name":"monalisa octocat","email":null}""";

    /// <summary>The email list of the documentation: one primary, verified address.</summary>
    public const string EmailsAnswer = """[{"email":"octocat@github.com","verified":true,"primary":true,"visibility":"public"}]""";

    /// <summary>A list whose primary address is not verified, and a verified address that is not primary.</summary>
    public const string UnverifiedPrimaryAnswer = """[{"email":"octocat@github.com","verified":false,"primary":true,"visibility":"public"},{"email":"other@example.com","verified":true,"primary":false,"visibility":null}]""";

    /// <summary>A list with several addresses, the primary verified one in the middle.</summary>
    public const string SeveralEmailsAnswer = """[{"email":"first@example.com","verified":true,"primary":false,"visibility":null},{"email":"octocat@github.com","verified":true,"primary":true,"visibility":"public"},{"email":"last@example.com","verified":false,"primary":false,"visibility":null}]""";

    /// <summary>GitHub's answer to a bad or revoked token.</summary>
    public const string BadCredentialsAnswer = """{"message":"Bad credentials","documentation_url":"https://docs.github.com/rest"}""";

    /// <summary>GitHub's answer to a missing resource or scope.</summary>
    public const string NotFoundAnswer = """{"message":"Not Found","documentation_url":"https://docs.github.com/rest"}""";

    /// <summary>Gets the host's callback address for the plugin.</summary>
    public static Uri RedirectUri { get; } = new("https://panel.example.com/api/portal/auth/external/github/callback");

    /// <summary>Builds the callback of one attempt.</summary>
    /// <param name="parameters">Other callback values, or <see langword="null"/> for none.</param>
    /// <returns>The callback context.</returns>
    public static SignInCallbackContext Callback(IReadOnlyDictionary<string, string>? parameters = null)
    {
        return new SignInCallbackContext(RedirectUri, Code, CodeVerifier, "unused-nonce", parameters ?? new Dictionary<string, string>());
    }

    /// <summary>Builds the challenge context of one attempt.</summary>
    /// <returns>The challenge context.</returns>
    public static SignInChallengeContext Challenge()
    {
        return new SignInChallengeContext(RedirectUri, State, "unused-nonce", CodeChallenge, "person@example.com");
    }
}
