namespace Wane.Infrastructure.Security;

using Microsoft.AspNetCore.Identity;
using Wane.Application.Common.Abstractions;

/// <summary>
/// Hashes and verifies passwords with the framework's <see cref="PasswordHasher{TUser}"/>.
/// </summary>
public sealed class Hasher : IHasher
{
    /// <summary>
    /// The framework hasher needs a user object, but the default implementation does not read it.
    /// This placeholder is passed instead, so the hash does not depend on any entity.
    /// </summary>
    private sealed class Placeholder;

    private static readonly Placeholder User = new();

    private readonly PasswordHasher<Placeholder> _passwordHasher = new();

    /// <summary>
    /// Returns the hash of a plain password, with a random salt included.
    /// </summary>
    /// <param name="password">The plain password.</param>
    /// <returns>The hash to store.</returns>
    public string HashPassword(string password) => _passwordHasher.HashPassword(User, password);

    /// <summary>
    /// Checks a plain password against a stored hash.
    /// </summary>
    /// <param name="hash">The stored hash.</param>
    /// <param name="password">The plain password to check.</param>
    /// <returns>
    /// <c>true</c> if the password matches. A match with an outdated hash format also counts as a match.
    /// </returns>
    public bool VerifyHash(string hash, string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(User, hash, password);
        return result
            is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
