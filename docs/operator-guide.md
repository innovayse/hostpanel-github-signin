# Sign in with GitHub: operator guide

This page explains how to create the GitHub OAuth App the plugin needs, which callback address to register, and how to
configure the plugin.

## 1. Create the OAuth App in GitHub

1. Sign in to GitHub with the account or organization that should own the app. For an organization, open the
   organization's **Settings**; for a personal account, open your profile menu, then **Settings**.
2. Open **Developer settings**, then **OAuth Apps**, then **New OAuth App** (for an organization the first time:
   **Register an application**).
3. Fill in the form:
   - **Application name**: the name people see on GitHub's consent page, for example your company name.
   - **Homepage URL**: your public website or panel address, for example `https://panel.example.com`.
   - **Authorization callback URL**: exactly
     `https://<panel host>/api/portal/auth/external/github/callback`, for example
     `https://panel.example.com/api/portal/auth/external/github/callback`. `github` is the plugin's provider key. Use the public
     https address clients reach the panel on; GitHub refuses a callback that does not match.
   - Leave **Enable Device Flow** off.
4. Select **Register application**.
5. Copy the **Client ID**.
6. Select **Generate a new client secret** and copy the secret at once: GitHub shows it only once. Treat it as a
   password and never paste it anywhere else.

The plugin asks people for the scopes `read:user` (read the profile) and `user:email` (read the email addresses). It
never asks for repository or write access.

## 2. Configure the plugin

Open **Integrations**, then **Sign in with GitHub**, in the admin panel.

| Setting | Required | What to enter |
|---|---|---|
| Client ID | yes | The Client ID from step 1. |
| Client secret | yes | The client secret from step 1. It is stored encrypted, never shown again and never written to a log. |
| Offer GitHub sign-up | no (on) | Whether GitHub's sign-in page offers to create a GitHub account. It does not decide whether a new panel client may be created; that is the panel's own sign-in setting. |

The **Sign in with GitHub** button appears on the client login page and on the profile page as soon as the client ID
and secret are saved.

## 3. How accounts are matched

The panel, not the plugin, decides what a GitHub sign-in means:

- A client signs in with GitHub only once the GitHub account is linked to it. The link is kept by the GitHub account's
  numeric id, so renaming the GitHub login changes nothing.
- A signed-in client links GitHub from the profile page, and can unlink it unless it is the last way to sign in.
- An existing client is matched by email only when GitHub reports that email as the account's **primary and verified**
  address. A GitHub account whose primary email is not verified can still sign in once linked, but is never matched by
  email.
- Whether a first sign-in creates a new client is the panel's sign-in setting.

## 4. Troubleshooting

| What you see | Why | What to do |
|---|---|---|
| GitHub shows "The redirect_uri is not associated with this application" | The callback URL in the OAuth App differs from the panel's address. | Set it to `https://<panel host>/api/portal/auth/external/github/callback` exactly. |
| Sign-in fails and the log says `ClientRejected` | Wrong client ID or secret, or a callback mismatch. | Generate a new secret and save both values again. |
| Sign-in fails and the log says `Unauthorized` | The code was used twice, or expired (GitHub codes live 10 minutes). | Start the sign-in again. |
| Sign-in fails and the log says `Unavailable` | GitHub could not be reached, answered a server error or rate limited the panel. | Check the server's outbound HTTPS access to `github.com` and `api.github.com`, then try again. |
| The client is not matched by email | The GitHub account's primary email is not verified, or the person did not grant `user:email`. | Verify the primary email on GitHub, or link GitHub from the profile page while signed in. |

The log never holds the client secret, the authorization code, the access token or an email address.

## 5. Rotating the secret

Generate a new client secret in the OAuth App, save it in the plugin settings, then delete the old secret in GitHub.
Linked accounts are not affected.
