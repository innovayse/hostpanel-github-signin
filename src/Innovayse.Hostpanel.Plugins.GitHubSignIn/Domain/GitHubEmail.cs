using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

/// <summary>One entry of GitHub's list of the authenticated user's email addresses.</summary>
/// <param name="Address">The email address.</param>
/// <param name="Primary">Whether it is the account's primary address.</param>
/// <param name="Verified">Whether GitHub verified the person controls it.</param>
public sealed partial record GitHubEmail([property: SecretMember] string Address, bool Primary, bool Verified);
