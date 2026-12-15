namespace Wane.Application.User;

using Wane.Domain.Entities;

public interface IUserRepository
{
    public Task<User?> GetUser(CancellationToken cancellationToken = default);
    public Task<User?> GetUserByName(
        string username,
        CancellationToken cancellationToken = default
    );
    public void CreateUser(User user);
    public Task<bool> AnyUserExists(CancellationToken cancellationToken = default);
}
