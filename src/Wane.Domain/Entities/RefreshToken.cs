using Wane.Domain.Common;

namespace Wane.Domain.Entities;

/// <summary>
/// A refresh token that was given to a client, kept as its hash. The token itself is never stored.
/// A token is used once: a refresh revokes it and issues a new one. It is valid while it is
/// neither revoked nor expired.
/// </summary>
public class RefreshToken
{
    /// <summary>The length of a SHA-256 hash written in hexadecimal, which is the length of every <see cref="TokenHash"/>.</summary>
    public const int HashLength = 64;

    /// <summary>The id of the token. A time-ordered GUID, generated when the object is created.</summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>The SHA-256 hash of the token, in hexadecimal. Unique.</summary>
    public string TokenHash { get; private set; }

    /// <summary>When the token was created, in UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>When the token stops being valid, in UTC.</summary>
    public DateTime ExpiresAt { get; private set; }

    /// <summary>When the token was revoked, in UTC. Empty while it has not been revoked.</summary>
    public DateTime? RevokedAt { get; private set; }

    /// <summary>The row version, set by the database on every write. It lets the database refuse a second save of a token that changed after it was read.</summary>
    public uint Version { get; private set; }

    /// <summary>Creates a token that is not revoked. The creation time is the current time.</summary>
    /// <param name="tokenHash">The SHA-256 hash of the token, in hexadecimal, with exactly <see cref="HashLength"/> characters.</param>
    /// <param name="createdAt">When the token is created, in UTC. The current time.</param>
    /// <param name="expiresAt">When the token stops being valid. It is converted to UTC and must not be in the past.</param>
    /// <exception cref="ArgumentException"><paramref name="tokenHash"/> is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="tokenHash"/> does not have exactly <see cref="HashLength"/> characters, or <paramref name="expiresAt"/> is in the past.
    /// </exception>
    public RefreshToken(string tokenHash, DateTime createdAt, DateTime expiresAt)
    {
        var expiresAtUtc = expiresAt.ToUniversalTime();
        Guard.NotBlank(tokenHash);
        Guard.ExactLength(tokenHash, HashLength);
        Guard.MinDate(expiresAtUtc, createdAt);
        CreatedAt = createdAt;
        ExpiresAt = expiresAtUtc;
        TokenHash = tokenHash;
    }

    /// <summary>Tells whether the token can still be used: it is neither revoked nor expired.</summary>
    /// <returns><c>true</c> if the token is valid.</returns>
    public bool IsActive(DateTime currentTime) => !IsRevoked() && !IsExpired(currentTime);

    /// <summary>Tells whether the token was revoked.</summary>
    /// <returns><c>true</c> if <see cref="RevokedAt"/> is set.</returns>
    public bool IsRevoked() => RevokedAt != null;

    /// <summary>Tells whether the expiry time has passed.</summary>
    /// <returns><c>true</c> if the current time is after <see cref="ExpiresAt"/>.</returns>
    public bool IsExpired(DateTime currentTime) => currentTime > ExpiresAt;

    /// <summary>
    /// Marks the token as revoked at the given time. A token that was already revoked is left as it is,
    /// so the time of the first revocation is kept and the call never throws.
    /// </summary>
    /// <param name="date">When the token is revoked. It is converted to UTC.</param>
    public void SetRevokedAt(DateTime date)
    {
        if (RevokedAt != null)
            return;

        RevokedAt = date.ToUniversalTime();
    }
}
