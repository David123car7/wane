namespace Wane.Application.Tests;

using Wane.Application.Common;
using Wane.Application.Tests.Fakes;
using Wane.Application.User;
using Wane.Domain.Entities;

public class UserServiceTests
{
    private readonly FakeUserRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeHasher _hasher = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_repository, _unitOfWork, _hasher);
    }

    // Puts a user in the fake repository, as if it was already stored
    private User AddUser(string username = "anna", string hash = "some-hash")
    {
        var user = new User(username, hash);
        _repository.CreateUser(user);
        return user;
    }

    [Theory]
    [InlineData("anna", "password")]
    public async Task CreateUser(string username, string password)
    {
        var response = await _service.CreateUser(username, password);

        var stored = Assert.Single(_repository.Users);
        Assert.Equal(username, stored.Username);
        Assert.Equal(_hasher.HashPassword(password), stored.Password);
        Assert.NotEqual(password, stored.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(username, response.Name);
    }

    [Theory]
    [InlineData("anna", "password")]
    public async Task CreateUserWithUserAllreadyCreated(string username, string password)
    {
        await _service.CreateUser(username, password);

        // A different username is refused too: the rule is one login per instance, not one per name
        await Assert.ThrowsAnyAsync<ConflictException>(() =>
            _service.CreateUser("maria", password)
        );

        Assert.Single(_repository.Users);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CreateUserWithBlankPassword(string password)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.CreateUser("anna", password));

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("anna kazzio")]
    [InlineData("ab")]
    public async Task CreateUserWithInvalidUsername(string username)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.CreateUser(username, "password")
        );

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateUserReturnsTheStoredUser()
    {
        var response = await _service.CreateUser("anna", "password");

        var stored = Assert.Single(_repository.Users);
        Assert.Equal(stored.Id, response.Id);
        Assert.Equal(stored.CreatedAt, response.CreatedAt);
    }

    [Fact]
    public async Task EditUserWithUnknownId()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.EditUser(Guid.NewGuid(), "maria", "new-password")
        );

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithNewUsername()
    {
        var user = AddUser();

        var response = await _service.EditUser(user.Id, "maria", null);

        Assert.Equal("maria", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.NotNull(response.UpdatedAt);
        Assert.Equal(user.UpdatedAt, response.UpdatedAt);
    }

    [Fact]
    public async Task EditUserWithNewPassword()
    {
        var user = AddUser();

        var response = await _service.EditUser(user.Id, null, "new-password");

        Assert.Equal("anna", user.Username);
        Assert.Equal(_hasher.HashPassword("new-password"), user.Password);
        Assert.NotEqual("new-password", user.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.NotNull(response.UpdatedAt);
    }

    [Fact]
    public async Task EditUserWithNewUsernameAndPasswordSavesOnce()
    {
        var user = AddUser();

        await _service.EditUser(user.Id, "maria", "new-password");

        Assert.Equal("maria", user.Username);
        Assert.Equal(_hasher.HashPassword("new-password"), user.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithNothingToChange()
    {
        var user = AddUser();

        var response = await _service.EditUser(user.Id, null, null);

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Null(response.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EditUserWithBlankPasswordChangesNothing(string password)
    {
        var user = AddUser();

        var response = await _service.EditUser(user.Id, null, password);

        Assert.Equal("some-hash", user.Password);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Null(response.UpdatedAt);
    }

    [Fact]
    public async Task EditUserWithInvalidUsernameChangesNothing()
    {
        var user = AddUser();

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.EditUser(user.Id, "an na", "new-password")
        );

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(User.PasswordMinLength)]
    [InlineData(User.PasswordMaxLength)]
    public async Task CreateUserWithValidPasswordLength(int length)
    {
        var password = new string('c', length);

        await _service.CreateUser("anna", password);

        var stored = Assert.Single(_repository.Users);
        Assert.Equal(_hasher.HashPassword(password), stored.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(User.PasswordMinLength - 1)]
    [InlineData(User.PasswordMaxLength + 1)]
    public async Task CreateUserWithInvalidPasswordLength(int length)
    {
        var password = new string('c', length);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.CreateUser("anna", password)
        );

        Assert.Empty(_repository.Users);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(User.PasswordMinLength)]
    [InlineData(User.PasswordMaxLength)]
    public async Task EditUserWithValidPasswordLength(int length)
    {
        var user = AddUser();
        var password = new string('c', length);

        await _service.EditUser(user.Id, null, password);

        Assert.Equal(_hasher.HashPassword(password), user.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(User.PasswordMinLength - 1)]
    [InlineData(User.PasswordMaxLength + 1)]
    public async Task EditUserWithInvalidPasswordLengthChangesNothing(int length)
    {
        var user = AddUser();
        var password = new string('c', length);

        // The username is valid, but it must not be applied when the password is rejected
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.EditUser(user.Id, "maria", password)
        );

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Null(user.UpdatedAt);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
