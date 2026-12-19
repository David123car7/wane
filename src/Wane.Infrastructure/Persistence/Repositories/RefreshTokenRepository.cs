using Microsoft.EntityFrameworkCore;
using Wane.Application.Auth.Abstractions;
using Wane.Domain.Entities;

namespace Wane.Infrastructure.Persistence.Repositories;

/// <summary>
/// The EF Core implementation of <see cref="IRefreshTokenRepository"/>. It only reads and records,
/// and the unit of work saves. The condition for an active token here has to say the same as
/// <see cref="RefreshToken.IsActive"/>.
/// </summary>
public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly WaneDbContext _context;

    /// <summary>Creates the repository on the context of the current request.</summary>
    /// <param name="context">The database context.</param>
    public RefreshTokenRepository(WaneDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public void CreateToken(RefreshToken token) => _context.RefreshTokens.Add(token);

    /// <inheritdoc />
    public Task<RefreshToken?> GetRefreshToken(
        string hash,
        CancellationToken cancellationToken = default
    ) => _context.RefreshTokens.FirstOrDefaultAsync(u => u.TokenHash == hash, cancellationToken);

    /// <inheritdoc />
    public Task<List<RefreshToken>> GetActiveTokens(
        DateTime currentTime,
        CancellationToken cancellationToken = default
    ) =>
        _context
            .RefreshTokens.Where(u => u.ExpiresAt > currentTime && u.RevokedAt == null)
            .ToListAsync(cancellationToken);
}
