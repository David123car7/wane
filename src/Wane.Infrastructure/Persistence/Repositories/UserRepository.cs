namespace Wane.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Wane.Application.User;
using Wane.Domain.Entities;
using Wane.Infrastructure.Persistence;

public class UserRepository : IUserRepository
{
    private readonly WaneDbContext _context;

    public UserRepository(WaneDbContext dbContext)
    {
        _context = dbContext;
    }

    public Task<User?> GetUserById(Guid id, CancellationToken cancellationToken = default) =>
        _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetUserByName(
        string username,
        CancellationToken cancellationToken = default
    ) => _context.Users.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

    public void CreateUser(User user) => _context.Users.Add(user);

    public Task<bool> UserExists(string username, CancellationToken cancellationToken = default) =>
        _context.Users.AnyAsync(u => u.Username == username, cancellationToken);
}
