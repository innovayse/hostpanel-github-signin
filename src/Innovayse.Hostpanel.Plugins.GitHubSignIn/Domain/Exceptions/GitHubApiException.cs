using System.Globalization;
using Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.GitHubSignIn.Domain.Exceptions;

/// <summary>
/// A call to GitHub that did not succeed. The message is built from fixed words and the HTTP status only: it never holds
/// the client secret, the authorization code, the access token, an email or a GitHub response body.
/// </summary>
public sealed class GitHubApiException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="GitHubApiException"/> class.</summary>
    /// <param name="operation">The operation that failed, a fixed word such as <c>exchange code</c>.</param>
    /// <param name="kind">Why it failed.</param>
    /// <param name="httpStatus">The HTTP status GitHub answered, or <see langword="null"/> when there was no answer.</param>
    public GitHubApiException(string operation, GitHubFailureKind kind, int? httpStatus = null)
        : base(Describe(operation, kind, httpStatus))
    {
        Operation = operation;
        Kind = kind;
        HttpStatus = httpStatus;
    }

    /// <summary>Gets the operation that failed.</summary>
    public string Operation { get; }

    /// <summary>Gets why the call failed.</summary>
    public GitHubFailureKind Kind { get; }

    /// <summary>Gets the HTTP status GitHub answered, or <see langword="null"/> when there was no answer.</summary>
    public int? HttpStatus { get; }

    /// <summary>Builds the fixed message of a failure.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="kind">Why it failed.</param>
    /// <param name="httpStatus">The HTTP status, or <see langword="null"/>.</param>
    /// <returns>The message.</returns>
    private static string Describe(string operation, GitHubFailureKind kind, int? httpStatus)
    {
        var status = httpStatus is { } code ? code.ToString(CultureInfo.InvariantCulture) : "none";
        return $"GitHub {operation} failed: {kind} (HTTP status {status}).";
    }
}
