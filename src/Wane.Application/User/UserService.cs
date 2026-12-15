namespace Wane.Application.User;

using Wane.Application.Common;
using Wane.Application.Common.Abstractions;
using Wane.Domain.Entities;

public class UserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;
    private readonly IHasher _hasher;

    public UserService(IUserRepository userRepository, IUnitOfWork unitOfWork, IHasher hasher)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _hasher = hasher;
    }

    public async Task<UserCreatedResponse> CreateUser(
        string username,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        User.ValidatePassword(password);

        if (await _userRepository.AnyUserExists(cancellationToken))
            throw new ConflictException(Errors.UserAllreadyCreated);

        string hash = _hasher.HashPassword(password);
        User user = new(username, hash);

        _userRepository.CreateUser(user);

        await _unitOfWork.SaveChanges(cancellationToken);

        return user.ToCreatedResponse();
    }

    public async Task<UserUpdatedResponse> EditUser(
        Guid userId,
        string? username,
        string? password,
        CancellationToken cancellationToken = default
    )
    {
        User user =
            await _userRepository.GetUserById(userId, cancellationToken)
            ?? throw new NotFoundException(userId);

        // A blank password means "not provided". A given one is checked before anything changes,
        // so a rejected password does not leave the user half edited.
        string? newPassword = string.IsNullOrWhiteSpace(password) ? null : password;
        if (newPassword != null)
            User.ValidatePassword(newPassword);

        bool updated = false;

        if (username != null)
        {
            user.SetUsername(username);
            updated = true;
        }

        if (newPassword != null)
        {
            string hash = _hasher.HashPassword(newPassword);
            user.SetPassword(hash);
            updated = true;
        }

        if (updated)
            await _unitOfWork.SaveChanges(cancellationToken);

        return user.ToUpdatedResponse();
    }
}
