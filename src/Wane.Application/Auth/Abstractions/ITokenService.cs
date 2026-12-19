namespace Wane.Application.Auth.Abstractions;

/// <summary>A new refresh token: the value for the client, and the hash that is stored.</summary>
/// <param name="Token">The token to give to the client. Never stored.</param>
/// <param name="Hash">The SHA-256 hash of the token, in hexadecimal. This is what the database keeps.</param>
/// <param name="ExpiresAt">When the token stops being valid, in UTC.</param>
public record GeneratedRefreshToken(string Token, string Hash, DateTime ExpiresAt);

/// <summary>
/// Makes and hashes the login tokens. It is defined in Application so the services do not depend on a
/// JWT library. Infrastructure provides the implementation.
/// </summary>
public interface ITokenService
{
    /// <summary>Makes a signed access token for the user.</summary>
    /// <param name="userId">The id of the user, written in the token.</param>
    /// <param name="username">The username, written in the token.</param>
    /// <param name="currentTime">The current time, in UTC. The token is valid from then for the configured minutes.</param>
    /// <returns>The access token, as a string.</returns>
    public string CreateAccessToken(Guid userId, string username, DateTime currentTime);

    /// <summary>Makes a new random refresh token, with its hash and expiry time.</summary>
    /// <param name="currentTime">The current time, in UTC. The token expires after the configured days.</param>
    /// <returns>The token for the client, the hash to store and the expiry time.</returns>
    public GeneratedRefreshToken GenerateRefreshToken(DateTime currentTime);

    /// <summary>Hashes a refresh token the way stored hashes are made, to look a token up.</summary>
    /// <param name="token">The refresh token that a client sent.</param>
    /// <returns>The SHA-256 hash, in hexadecimal.</returns>
    public string HashRefreshToken(string token);
}
