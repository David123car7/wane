namespace Wane.Application.Users.Abstractions;

using Wane.Domain.Entities;

/// <summary>
/// Reads and records <see cref="User"/> rows. It never saves: the unit of work does.
/// An instance has a single login, so there is no lookup by id.
/// </summary>
public interface IUserRepository
{
    /// <summary>Gets the login.</summary>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>The user, or <c>null</c> if no login has been created yet.</returns>
    public Task<User?> GetUser(CancellationToken cancellationToken = default);

    /// <summary>Tells whether a user has exactly this username.</summary>
    /// <param name="username">The username to look for.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns><c>true</c> if a user has the username.</returns>
    public Task<bool> UsernameExists(
        string username,
        CancellationToken cancellationToken = default
    );

    /// <summary>Records a new user, to be inserted by the next save.</summary>
    /// <param name="user">The user to add.</param>
    public void CreateUser(User user);

    /// <summary>Tells whether the login has been created.</summary>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns><c>true</c> if a user exists.</returns>
    public Task<bool> AnyUserExists(CancellationToken cancellationToken = default);
}
