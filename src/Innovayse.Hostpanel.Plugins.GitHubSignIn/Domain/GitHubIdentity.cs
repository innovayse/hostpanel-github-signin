using System.Globalization;
using Hostpanel.Sdk.Plugins.SignIn;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain;

/// <summary>
/// Turns what GitHub said about the person into the <see cref="ExternalIdentity"/> the host links. The subject is the
/// numeric user id (the login can be renamed and then reused by someone else). The email is only the entry that is both
/// primary and verified; the public profile email is never used. GitHub gives one display name, so it goes whole into
/// <see cref="ExternalIdentity.GivenName"/> and the family name stays empty: splitting a name guesses wrong for many people.
/// </summary>
public static class GitHubIdentity
{
    /// <summary>Builds the identity.</summary>
    /// <param name="account">The authenticated user.</param>
    /// <param name="emails">The user's email list, or <see langword="null"/> when GitHub did not give it.</param>
    /// <returns>The identity, or <see langword="null"/> when GitHub gave no usable user id.</returns>
    public static ExternalIdentity? From(GitHubAccount account, IReadOnlyList<GitHubEmail>? emails)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (account.Id <= 0)
        {
            return null;
        }

        var email = VerifiedPrimary(emails);
        return new ExternalIdentity(
            account.Id.ToString(CultureInfo.InvariantCulture),
            email,
            email is not null,
            DisplayName(account.Name),
            null);
    }

    /// <summary>Finds the address that is both primary and verified.</summary>
    /// <param name="emails">The email list, or <see langword="null"/>.</param>
    /// <returns>The address, or <see langword="null"/> when there is no such entry or it is too long to store.</returns>
    public static string? VerifiedPrimary(IReadOnlyList<GitHubEmail>? emails)
    {
        if (emails is null)
        {
            return null;
        }

        foreach (var entry in emails)
        {
            if (entry.Primary && entry.Verified)
            {
                var address = entry.Address.Trim();
                if (address.Length == 0 || address.Length > SignInLimits.MaxEmailLength || !address.Contains('@', StringComparison.Ordinal))
                {
                    return null;
                }

                return address;
            }
        }

        return null;
    }

    /// <summary>Trims the display name and cuts it to the length the host stores.</summary>
    /// <param name="name">The name, or <see langword="null"/>.</param>
    /// <returns>The name, or <see langword="null"/> when blank.</returns>
    private static string? DisplayName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var trimmed = name.Trim();
        return trimmed.Length > SignInLimits.MaxNameLength ? trimmed[..SignInLimits.MaxNameLength] : trimmed;
    }
}
