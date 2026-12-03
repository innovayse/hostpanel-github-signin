# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-02

### Added

- Sign in with GitHub (`github-signin`, type `App`, capability `signIn`, provider key `github`) built on
  `Hostpanel.Sdk` 3.19.0 (`ISignInPlugin`), for host 0.12.0 and later.
- The authorization address uses the OAuth 2.0 authorization code flow with PKCE (S256), the scopes
  `read:user user:email`, the host's state unchanged, and the operator's `allow_signup` choice.
- The code is exchanged with the client secret and the PKCE verifier; a token answer with an `error`
  (wrong, reused or expired code) is an invalid token, a wrong client credential or callback address is not configured.
- The identity's subject is the numeric GitHub user id. Only the primary, verified email from `/user/emails` is passed on;
  otherwise the email is empty and unverified. The public profile email is never used.
- An unreachable GitHub, a server error or a rate limit answers provider unavailable; a refused token answers invalid
  token. The client secret is a secret setting; the access token is never stored, logged, thrown or returned.
