# Hostpanel Sign in with GitHub plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/) |
[Operator guide](docs/operator-guide.md) |
[Discord](https://discord.gg/NfqTkyTgD)

A sign-in provider for [Hostpanel](https://github.com/innovayse/hostpanel), owned and published by Innovayse, that lets
clients sign in with their GitHub account (innovayse/hostpanel#1134). It implements the SDK's generic sign-in contract
(`ISignInPlugin` in `Hostpanel.Sdk.Plugins.SignIn`, capability `signIn`). It is an external plugin: a separate .NET class
library that references only the published `Hostpanel.Sdk` package and is never added to the host.

- Plugin id: `github-signin`, provider key `github`, type `App`, manifest version 2, capability `signIn`.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`, the first release with
  `ISignInPlugin`. Minimum host 0.12.0.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## Who does what

The **host** owns the whole flow around the plugin: it generates the `state`, the nonce and the PKCE verifier, stores
them server side bound to the browser, accepts the callback at `/api/portal/auth/external/github/callback`, refuses a state it
does not know or has already used, and decides every account question: a client signs in only through a GitHub identity
already linked to it, links a new one only while signed in (profile page), is matched by email only when the email is
verified, may be created on first sign-in when the operator allows it, and can never unlink the last way to sign in. It
shows the button only when `IsConfigured` is true.

The **plugin** only talks to GitHub:

| Step | GitHub endpoint | Notes |
|---|---|---|
| `CreateChallengeAsync` | `GET https://github.com/login/oauth/authorize` (browser) | `client_id`, `redirect_uri`, `scope=read:user user:email`, `state`, `code_challenge`, `code_challenge_method=S256`, `allow_signup`. Contacts nobody. Response mode `Query`. |
| `CompleteAsync`, step 1 | `POST https://github.com/login/oauth/access_token` | Form `client_id`, `client_secret`, `code`, `redirect_uri`, `code_verifier`; `Accept: application/json`. GitHub answers a refused code with HTTP 200 and an `error` member. |
| `CompleteAsync`, step 2 | `GET https://api.github.com/user` | `Authorization: Bearer`, `User-Agent`, `X-GitHub-Api-Version: 2022-11-28`. The numeric `id` becomes the subject. |
| `CompleteAsync`, step 3 | `GET https://api.github.com/user/emails` | Only the entry with `primary: true` **and** `verified: true` becomes the email. |

The answer to the host:

| Situation | Answer |
|---|---|
| Everything verified | `Succeeded(ExternalIdentity)`: `Subject` = numeric GitHub user id (never the login, which can be renamed and reused), `Email` = primary verified address or `null`, `EmailVerified` = whether there is one, `GivenName` = GitHub's display name whole, `FamilyName` = `null` |
| No primary verified email, or GitHub refuses `/user/emails` (403/404, e.g. the scope was removed) | `Succeeded` with `Email = null`, `EmailVerified = false`; the host then never links by email. The public profile email is never used. |
| The callback carries `error` (the person declined) | `Failed(AccessDenied)` |
| Token answer with `error` (`bad_verification_code`: wrong, reused or expired code), or 401 on the API | `Failed(InvalidToken)` |
| Token answer `incorrect_client_credentials` or `redirect_uri_mismatch`, or a setting missing | `Failed(NotConfigured)` |
| GitHub unreachable, timed out, 5xx, 429, a spent rate limit, or an unreadable answer | `Failed(ProviderUnavailable)` |
| `/user` without an id | `Failed(IdentityIncomplete)` |

The access token is used for the two reads and dropped: never stored, logged, thrown or returned. The client secret is a
secret setting, sent only in the token request. Logs hold the failing operation, the failure kind and the HTTP status
only.

GitHub gives one free-text display name, so it goes whole into `GivenName` and `FamilyName` stays empty: splitting a
name guesses wrong for many people.

The settings and how to create the OAuth App are in the [operator guide](docs/operator-guide.md).

## Assumptions to verify

1. **The SDK contract, not the issue's.** The issue names `IIdentityPlugin` / `IClientResolver` (`Hostpanel.Sdk.Plugins.Identity`);
   this plugin implements `ISignInPlugin` (`Hostpanel.Sdk.Plugins.SignIn`, SDK 3.19.0) instead, and all account rules of
   the issue (create on first sign-in, link from the profile, never unlink the last method, single-use state, button only
   when configured) are the host's, not the plugin's.
2. **PKCE.** GitHub's "Authorizing OAuth apps" page documents `code_challenge` / `code_challenge_method` (S256 only, `plain`
   refused) on the authorize request and `code_verifier` on the token request. The plugin always sends them; verify on
   a real OAuth App that GitHub accepts the host's verifier length.
3. **Host callback address** is `https://<panel host>/api/portal/auth/external/github/callback`, derived from the provider key
   `github`; verify against the host's sign-in routes before writing it into the operator guide of a release.
4. **Token errors with HTTP 200.** `bad_verification_code` (wrong, reused or expired code) maps to `InvalidToken`;
   `incorrect_client_credentials` and `redirect_uri_mismatch` map to `NotConfigured`. The exact error names come from
   GitHub's "Troubleshooting OAuth app access token request errors" page.
5. **The settings key prefix** is `integration:github-signin:*` (plugin id), as for the other plugins, and the host passes
   `IConfiguration`, `ILogger<T>` and `IHttpClientFactory` to the public constructor of a `signIn` App plugin.
6. **The host does not follow redirects** for the HTTP client it gives a plugin (3.7.0 and later); `EnsureFinalHost` is
   checked as well.
7. **`/user/emails` refused (403/404) means no email**, not a failed sign-in; a 403 with `x-ratelimit-remaining: 0` or a
   429 is a rate limit and means `ProviderUnavailable`.
8. **OAuth App, not GitHub App.** The guide describes a classic OAuth App with non-expiring user tokens. With a GitHub App
   the token answer adds `refresh_token`/`expires_in`, which the plugin ignores, and scopes do not apply.
9. **`allow_signup`** is a plugin setting (default on) that only controls GitHub's own sign-up link; whether a new panel
   client may be created stays a host setting.
10. **Icon.** `assets/icon.png` is a copy of the Twilio plugin's icon as a placeholder; replace it with a GitHub mark that
    respects GitHub's logo guidelines before the first release.
11. **No `login` hint.** GitHub's `login` parameter takes a user name, while the host's `LoginHint` is an email, so it is
    not sent.

## Layout

See [rules/plugin.md](rules/plugin.md). `src/` holds the plugin in `Domain/`, `Application/` and `Infrastructure/`;
`tests/` mirrors it, with `StubHttpServer` answering the reply bodies of GitHub's documentation.

## Building and releasing

Build and test in a container (see [rules/testing.md](rules/testing.md)). CI (`.github/workflows/ci.yml`) builds with
warnings as errors, runs the tests and stages the package. A version tag `vX.Y.Z` runs `release.yml`, which signs the
package in the protected `release` environment and uploads it to the marketplace (see
[rules/plugin.md](rules/plugin.md#signing-and-release)).
