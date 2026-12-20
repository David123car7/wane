namespace Wane.Application.Tests;

using Wane.Application.Common;
using Wane.Application.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using Wane.Application.Users;
using Wane.Application.Users.Dtos;
using Wane.Domain.Entities;

public class UserServiceTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly FakeUserRepository _repository = new();
    private readonly FakeRefreshTokenRepository _tokens = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeHasher _hasher = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_repository, _unitOfWork, _tokens, _hasher, _time);
    }

    // Puts a refresh token that can still be used in the fake repository, as if a device was signed in
    private RefreshToken AddActiveToken(char hashCharacter)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var token = new RefreshToken(
            new string(hashCharacter, RefreshToken.HashLength),
            now,
            now.AddDays(30)
        );
        _tokens.CreateToken(token);
        return token;
    }

    // Puts a user in the fake repository, as if it was already stored
    private User AddUser(string username = "anna", string hash = "some-hash")
    {
        var user = new User(username, hash, _time.GetUtcNow().UtcDateTime);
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
    public async Task CreateUserWithUserAlreadyCreated(string username, string password)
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
    public async Task EditUserWithNoUser()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.EditUser(new EditUserRequest { Username = "maria", Password = "new-password" })
        );

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithNewUsername()
    {
        var user = AddUser();

        var response = await _service.EditUser(new EditUserRequest { Username = "maria", Password = null });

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

        var response = await _service.EditUser(new EditUserRequest { Username = null, Password = "new-password" });

        Assert.Equal("anna", user.Username);
        Assert.Equal(_hasher.HashPassword("new-password"), user.Password);
        Assert.NotEqual("new-password", user.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.NotNull(response.UpdatedAt);
    }

    [Fact]
    public async Task EditUserWithNewPasswordRevokesTheActiveTokens()
    {
        AddUser();
        var deviceA = AddActiveToken('a');
        var deviceB = AddActiveToken('b');
        // A token revoked earlier is not touched, so its first revocation time is kept
        var earlier = _time.GetUtcNow().UtcDateTime.AddDays(-1);
        var alreadyRevoked = AddActiveToken('c');
        alreadyRevoked.SetRevokedAt(earlier);

        await _service.EditUser(new EditUserRequest { Username = null, Password = "new-password" });

        Assert.True(deviceA.IsRevoked());
        Assert.True(deviceB.IsRevoked());
        Assert.Equal(earlier, alreadyRevoked.RevokedAt);
        // The password and the revocations are saved together
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithNewUsernameKeepsTheTokens()
    {
        AddUser();
        var token = AddActiveToken('a');

        await _service.EditUser(new EditUserRequest { Username = "maria", Password = null });

        Assert.False(token.IsRevoked());
    }

    [Fact]
    public async Task EditUserWithInvalidPasswordKeepsTheTokens()
    {
        AddUser();
        var token = AddActiveToken('a');

        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.EditUser(new EditUserRequest { Username = null, Password = " " }));

        Assert.False(token.IsRevoked());
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithNewPasswordAndConcurrentChange()
    {
        AddUser();
        AddActiveToken('a');
        // A refresh changed a token while the password was being changed, so the save is refused
        _unitOfWork.ThrowOnSave = new ConcurrencyException("changed");

        // The caller learns that nothing was saved, so it can try again
        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _service.EditUser(new EditUserRequest { Username = null, Password = "new-password" })
        );
    }

    [Fact]
    public async Task EditUserWithNewUsernameAndPasswordSavesOnce()
    {
        var user = AddUser();

        await _service.EditUser(new EditUserRequest { Username = "maria", Password = "new-password" });

        Assert.Equal("maria", user.Username);
        Assert.Equal(_hasher.HashPassword("new-password"), user.Password);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithNothingToChange()
    {
        var user = AddUser();

        var response = await _service.EditUser(new EditUserRequest { Username = null, Password = null });

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Null(response.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EditUserWithBlankPasswordThrowsAndChangesNothing(string password)
    {
        var user = AddUser();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.EditUser(new EditUserRequest { Username = null, Password = password }));

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EditUserWithBlankUsernameThrowsAndChangesNothing(string username)
    {
        var user = AddUser();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.EditUser(new EditUserRequest { Username = username, Password = null }));

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUserWithInvalidUsernameChangesNothing()
    {
        var user = AddUser();

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.EditUser(new EditUserRequest { Username = "an na", Password = "new-password" })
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

        await _service.EditUser(new EditUserRequest { Username = null, Password = password });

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
            _service.EditUser(new EditUserRequest { Username = "maria", Password = password })
        );

        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Null(user.UpdatedAt);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
