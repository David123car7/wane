namespace Wane.Application.Common.Abstractions;

/// <summary>
/// Hashes and checks passwords. It is defined in Application so the services do not depend on a
/// hashing library. Infrastructure provides the implementation.
/// </summary>
public interface IHasher
{
    /// <summary>Hashes a plain password. The hash is salted, so the same password gives a different hash each time.</summary>
    /// <param name="password">The plain password.</param>
    /// <returns>The hash to store.</returns>
    public string HashPassword(string password);

    /// <summary>Checks a plain password against a stored hash.</summary>
    /// <param name="hash">The stored hash.</param>
    /// <param name="password">The plain password to check.</param>
    /// <returns><c>true</c> if the password matches the hash.</returns>
    public bool VerifyHash(string hash, string password);
}
