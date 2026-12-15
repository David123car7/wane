using System.Security.Cryptography;

namespace Wane.Host.Seeding;

/// <summary>
/// Generates the password of the first login when none is configured. It uses the cryptographic
/// random generator, so the result cannot be predicted.
/// </summary>
internal static class PasswordGenerator
{
    /// <summary>
    /// The characters of a generated password: letters and digits, so it can be copied from a log
    /// and typed in a shell without escaping.
    /// </summary>
    private const string PasswordAlphabet =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    /// <summary>
    /// Length of a generated password. It is inside the password policy, from
    /// <see cref="Wane.Domain.Entities.User.PasswordMinLength"/> to
    /// <see cref="Wane.Domain.Entities.User.PasswordMaxLength"/> characters.
    /// </summary>
    private const int PasswordLength = 15;

    /// <summary>Generates a new random password.</summary>
    /// <returns>A password of <see cref="PasswordLength"/> letters and digits.</returns>
    public static string GeneratePassword()
    {
        return RandomNumberGenerator.GetString(PasswordAlphabet, PasswordLength);
    }
}
