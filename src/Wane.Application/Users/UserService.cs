namespace Wane.Application.Users;

using Wane.Application.Auth.Abstractions;
using Wane.Application.Auth.Dtos;
using Wane.Application.Common;
using Wane.Application.Common.Abstractions;
using Wane.Application.Users.Abstractions;
using Wane.Application.Users.Dtos;
using Wane.Domain.Entities;

/// <summary>
/// The use cases of the login: create it and change it. An instance has a single login, so there is
/// no id in any of them. A new password revokes every active refresh token.
/// </summary>
public class UserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IHasher _hasher;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service. The repositories and the unit of work share the context of the current request.</summary>
    /// <param name="userRepository">Reads and records the login.</param>
    /// <param name="unitOfWork">Saves the changes of a use case.</param>
    /// <param name="refreshTokenRepository">Reads the refresh tokens, to revoke them when the password changes.</param>
    /// <param name="hasher">Hashes the password.</param>
    /// <param name="timeProvider">The clock of the server, the only source of the current time.</param>
    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IRefreshTokenRepository refreshTokenRepository,
        IHasher hasher,
        TimeProvider timeProvider
    )
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _hasher = hasher;
        _timeProvider = timeProvider;
    }

    /// <summary>Creates the login, with the password stored as a hash. An instance has only one.</summary>
    /// <param name="username">The username.</param>
    /// <param name="password">The plain password, checked against the password rules before it is hashed.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id, the username and the creation time of the new user.</returns>
    /// <exception cref="ArgumentException">The username or the password breaks the rules of the <see cref="User"/> entity.</exception>
    /// <exception cref="ConflictException">A login exists already, also when another request created it first.</exception>
    public async Task<UserCreatedResponse> CreateUser(
        string username,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        User.ValidatePassword(password);

        if (await _userRepository.AnyUserExists(cancellationToken))
            throw new ConflictException(UserErrors.UserAlreadyCreated);

        string hash = _hasher.HashPassword(password);
        User user = new(username, hash, _timeProvider.GetUtcNow().UtcDateTime);

        _userRepository.CreateUser(user);

        await _unitOfWork.SaveChanges(cancellationToken);

        return user.ToCreatedResponse();
    }

    /// <summary>
    /// Changes the username, the password or both. A field of the request that is <c>null</c> is left as it is.
    /// A new password also revokes every active refresh token, in the same save, so the sessions
    /// started with the old password end.
    /// </summary>
    /// <param name="editUserRequest">The new username and the new password. Each one may be <c>null</c> to keep the current value.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id of the user and when it was last changed.</returns>
    /// <exception cref="NotFoundException">No login has been created yet.</exception>
    /// <exception cref="ArgumentException">The username or the password breaks the rules of the <see cref="User"/> entity.</exception>
    /// <exception cref="ConcurrencyException">A refresh token was changed by another request while the password was being changed. Nothing is saved.</exception>
    public async Task<UserUpdatedResponse> EditUser(
        EditUserRequest editUserRequest,
        CancellationToken cancellationToken = default
    )
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;

        User user =
            await _userRepository.GetUser(cancellationToken)
            ?? throw new NotFoundException(UserErrors.UserNotFound);

        if (editUserRequest.Password != null)
            User.ValidatePassword(editUserRequest.Password);

        bool updated = false;
        if (editUserRequest.Username != null)
        {
            user.SetUsername(editUserRequest.Username, now);
            updated = true;
        }
        if (editUserRequest.Password != null)
        {
            string hash = _hasher.HashPassword(editUserRequest.Password);
            user.SetPassword(hash, now);
            updated = true;

            var activeTokens = await _refreshTokenRepository.GetActiveTokens(
                now,
                cancellationToken
            );

            foreach (var token in activeTokens)
                token.SetRevokedAt(now);
        }

        if (updated)
            await _unitOfWork.SaveChanges(cancellationToken);

        return user.ToUpdatedResponse();
    }
}
