using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

/// <summary>The part of the authenticated GitHub user the plugin uses.</summary>
/// <param name="Id">The numeric GitHub user id, stable for the life of the account; 0 or less when GitHub gave none.</param>
/// <param name="Name">The display name the person set, or <see langword="null"/>.</param>
public sealed partial record GitHubAccount(long Id, [property: SecretMember] string? Name);
