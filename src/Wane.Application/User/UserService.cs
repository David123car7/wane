namespace Wane.Application.User;

using Wane.Application.Common;
using Wane.Application.Common.Abstractions;
using Wane.Domain.Entities;

public class UserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserCreatedResponse> CreateUser(
        string username,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new BadRequestException("Invalid username");
        else if (string.IsNullOrWhiteSpace(password))
            throw new BadRequestException("Invalid password");

        if (await _userRepository.UserExists(username, cancellationToken))
            throw new ConflictException(Errors.UsernameAllreadyExists(username));

        User user = new(username, password);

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
        bool updated = false;
        User user =
            await _userRepository.GetUserById(userId, cancellationToken)
            ?? throw new NotFoundException(userId);

        if (!string.IsNullOrWhiteSpace(username) && !string.Equals(username, user.Username))
        {
            if (await _userRepository.UserExists(username, cancellationToken))
                throw new ConflictException(Errors.UsernameAllreadyExists(username));

            user.SetUsername(username);
            updated = true;
        }
        if (!string.IsNullOrWhiteSpace(password))
        {
            user.SetPassword(password);
            updated = true;
        }

        if (updated)
            await _unitOfWork.SaveChanges(cancellationToken);

        return user.ToUpdatedResponse();
    }
}
