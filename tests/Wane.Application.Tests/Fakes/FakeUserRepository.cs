namespace Wane.Application.Tests.Fakes;

using Wane.Application.Users;
using Wane.Application.Users.Abstractions;
using Wane.Domain.Entities;

/// <summary>
/// An in-memory <see cref="IUserRepository"/>: the <see cref="Users"/> list stands in for the database.
/// A test can add users to the list before the call, and read it afterwards to see what was stored.
/// </summary>
internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetUser(CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.FirstOrDefault());

    public Task<bool> UsernameExists(
        string username,
        CancellationToken cancellationToken = default
    ) => Task.FromResult(Users.Any(u => u.Username == username));

    public void CreateUser(User user) => Users.Add(user);

    public Task<bool> AnyUserExists(CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Any());
}
