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
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentNullException(nameof(password));

        if (await _userRepository.UserExists(username, cancellationToken))
            throw new ConflictException(Errors.UsernameAllreadyExists(username));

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

        bool updated = false;

        if (username != null)
        {
            user.SetUsername(username);
            updated = true;
        }

        //the password check will be moved to the dto
        if (!string.IsNullOrWhiteSpace(password))
        {
            string hash = _hasher.HashPassword(password);
            user.SetPassword(hash);
            updated = true;
        }

        if (updated)
            await _unitOfWork.SaveChanges(cancellationToken);

        return user.ToUpdatedResponse();
    }
}
