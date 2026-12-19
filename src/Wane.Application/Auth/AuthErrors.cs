namespace Wane.Application.Auth;

/// <summary>
/// The messages of the errors raised by <see cref="AuthService"/>. Each one is the same whatever
/// part was wrong, so a response never tells an attacker what to fix.
/// </summary>
public static class AuthErrors
{
    /// <summary>The username or the password is wrong. It does not say which.</summary>
    public const string InvalidLogin = "Invalid username or password";

    /// <summary>The refresh token is unknown, expired, revoked or could not be rotated.</summary>
    public const string InvalidRefreshToken = "Invalid refresh token";
}
