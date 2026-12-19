namespace Wane.Application.Tests.Fakes;

using Wane.Application.Auth.Abstractions;
using Wane.Domain.Entities;

/// <summary>
/// An in-memory <see cref="IRefreshTokenRepository"/>: the <see cref="Tokens"/> list stands in for the database.
/// A test can add tokens to the list before the call, and read it afterwards to see what was stored.
/// </summary>
internal sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    public List<RefreshToken> Tokens { get; } = [];

    public void CreateToken(RefreshToken token) => Tokens.Add(token);

    public Task<List<RefreshToken>> GetActiveTokens(
        DateTime currentTime,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            Tokens.Where(t => t.ExpiresAt > currentTime && t.RevokedAt == null).ToList()
        );

    public Task<RefreshToken?> GetRefreshToken(
        string hash,
        CancellationToken cancellationToken = default
    ) => Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == hash));
}
