namespace Wane.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Wane.Application.Users;
using Wane.Application.Users.Abstractions;
using Wane.Domain.Entities;
using Wane.Infrastructure.Persistence;

/// <summary>
/// The EF Core implementation of <see cref="IUserRepository"/>. It only reads and records, and the
/// unit of work saves.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly WaneDbContext _context;

    /// <summary>Creates the repository on the context of the current request.</summary>
    /// <param name="dbContext">The database context.</param>
    public UserRepository(WaneDbContext dbContext)
    {
        _context = dbContext;
    }

    /// <inheritdoc />
    public Task<User?> GetUser(CancellationToken cancellationToken = default) =>
        _context.Users.FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> UsernameExists(
        string username,
        CancellationToken cancellationToken = default
    ) => _context.Users.AnyAsync(u => u.Username == username, cancellationToken);

    /// <inheritdoc />
    public void CreateUser(User user) => _context.Users.Add(user);

    /// <inheritdoc />
    public Task<bool> AnyUserExists(CancellationToken cancellationToken = default) =>
        _context.Users.AnyAsync(cancellationToken);
}
