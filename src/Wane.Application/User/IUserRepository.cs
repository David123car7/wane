namespace Wane.Application.User;

using Wane.Domain.Entities;

public interface IUserRepository
{
    public Task<User?> GetUserById(Guid id, CancellationToken cancellationToken = default);
    public Task<User?> GetUserByName(
        string username,
        CancellationToken cancellationToken = default
    );
    public void CreateUser(User user);
    public Task<bool> UserExists(string username, CancellationToken cancellationToken = default);
}
