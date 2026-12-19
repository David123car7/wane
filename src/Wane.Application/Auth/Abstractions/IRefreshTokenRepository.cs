using Wane.Domain.Entities;

namespace Wane.Application.Auth.Abstractions;

/// <summary>
/// Reads and records <see cref="RefreshToken"/> rows. It never saves: the unit of work does.
/// A token is changed through its own methods, for example <see cref="RefreshToken.SetRevokedAt"/>,
/// and the change is saved with the rest of the use case.
/// </summary>
public interface IRefreshTokenRepository
{
    /// <summary>Records a new token, to be inserted by the next save.</summary>
    /// <param name="token">The token to add.</param>
    public void CreateToken(RefreshToken token);

    /// <summary>Gets the tokens that are neither revoked nor expired.</summary>
    /// <param name="currentTime">The current time, in UTC. A token is expired after its expiry time.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>The active tokens, possibly none. They are tracked, so revoking them is saved by the next save.</returns>
    public Task<List<RefreshToken>> GetActiveTokens(
        DateTime currentTime,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Gets a token by its hash, whatever its state. The caller tells an unknown token, a revoked one,
    /// an expired one and an active one apart.
    /// </summary>
    /// <param name="hash">The SHA-256 hash of the token, in hexadecimal.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>The token, or <c>null</c> if no token has this hash.</returns>
    public Task<RefreshToken?> GetRefreshToken(
        string hash,
        CancellationToken cancellationToken = default
    );
}
