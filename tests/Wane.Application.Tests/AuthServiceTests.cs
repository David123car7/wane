namespace Wane.Application.Tests;

using Wane.Application.Auth;
using Microsoft.Extensions.Time.Testing;
using Wane.Application.Auth.Dtos;
using Wane.Application.Common;
using Wane.Application.Tests.Fakes;
using Wane.Domain.Entities;

public class AuthServiceTests
{
    private const string Username = "anna";
    private const string Password = "password";

    private readonly FakeUserRepository _users = new();
    private readonly FakeRefreshTokenRepository _tokens = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeHasher _hasher = new();
    private readonly FakeTokenService _tokenService = new();
    private readonly FakeTimeProvider _time = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_hasher, _unitOfWork, _tokenService, _tokens, _users, _time);
    }

    private static LoginRequest Request(string username, string password) =>
        new() { Username = username, Password = password };

    // Puts the login in the fake repository, as if it was already created
    private User AddUser()
    {
        var user = new User(Username, _hasher.HashPassword(Password), _time.GetUtcNow().UtcDateTime);
        _users.CreateUser(user);
        return user;
    }

    [Fact]
    public async Task Login()
    {
        var user = AddUser();

        var response = await _service.Login(Request(Username, Password), CancellationToken.None);

        Assert.Equal($"access:{user.Id}:{Username}", response.AccessToken);
        var stored = Assert.Single(_tokens.Tokens);
        // The client gets the token, the database keeps only its hash
        Assert.NotEqual(response.RefreshToken, stored.TokenHash);
        Assert.Equal(_tokenService.HashRefreshToken(response.RefreshToken), stored.TokenHash);
        Assert.False(stored.IsRevoked());
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task LoginWithWrongUsername()
    {
        AddUser();

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.Login(Request("maria", Password), CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidLogin, exception.Message);
        Assert.Empty(_tokens.Tokens);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task LoginWithWrongPassword()
    {
        AddUser();

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.Login(Request(Username, "wrong-password"), CancellationToken.None)
        );

        // The same message as for a wrong username, so the response does not say which one it was
        Assert.Equal(AuthErrors.InvalidLogin, exception.Message);
        Assert.Empty(_tokens.Tokens);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSession()
    {
        var user = AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);

        var response = await _service.RefreshSession(login.RefreshToken, CancellationToken.None);

        Assert.Equal($"access:{user.Id}:{Username}", response.AccessToken);
        Assert.NotEqual(login.RefreshToken, response.RefreshToken);
        Assert.Equal(2, _tokens.Tokens.Count);
        var old = _tokens.Tokens.Single(t =>
            t.TokenHash == _tokenService.HashRefreshToken(login.RefreshToken)
        );
        var current = _tokens.Tokens.Single(t =>
            t.TokenHash == _tokenService.HashRefreshToken(response.RefreshToken)
        );
        // The token that was presented is used up, the new one is the only valid token
        Assert.True(old.IsRevoked());
        Assert.False(current.IsRevoked());
        Assert.Equal(2, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSessionWithUnknownToken()
    {
        AddUser();

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession("unknown", CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
        Assert.Empty(_tokens.Tokens);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSessionWithExpiredToken()
    {
        AddUser();
        var now = _time.GetUtcNow().UtcDateTime;
        var hash = _tokenService.HashRefreshToken("expired");
        _tokens.CreateToken(new RefreshToken(hash, now.AddDays(-31), now.AddDays(-1)));

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession("expired", CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
        // An expired token is not reuse: it is not revoked and nothing is saved
        Assert.Single(_tokens.Tokens);
        Assert.False(_tokens.Tokens[0].IsRevoked());
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSessionWithRevokedTokenRevokesAllActiveTokens()
    {
        AddUser();
        // Two devices are signed in
        var deviceA = await _service.Login(Request(Username, Password), CancellationToken.None);
        await _service.Login(Request(Username, Password), CancellationToken.None);
        // Device A refreshes, so its first token is revoked
        await _service.RefreshSession(deviceA.RefreshToken, CancellationToken.None);
        var saves = _unitOfWork.SaveCount;

        // The first token of A is presented again
        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession(deviceA.RefreshToken, CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
        // Everything is revoked, the token of B and the newest token of A included
        Assert.Equal(3, _tokens.Tokens.Count);
        Assert.All(_tokens.Tokens, t => Assert.True(t.IsRevoked()));
        Assert.Equal(saves + 1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSessionWithConcurrentChange()
    {
        AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);
        // Another request rotated the same token first, so this save is refused
        _unitOfWork.ThrowOnSave = new ConcurrencyException("changed");

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession(login.RefreshToken, CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
    }

    [Fact]
    public async Task RefreshSessionWithRevokedAndExpiredTokenRevokesNothing()
    {
        AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);
        var now = _time.GetUtcNow().UtcDateTime;
        var expired = new RefreshToken(
            _tokenService.HashRefreshToken("expired"),
            now.AddDays(-31),
            now.AddDays(-1)
        );
        expired.SetRevokedAt(now.AddDays(-20));
        _tokens.CreateToken(expired);
        var saves = _unitOfWork.SaveCount;

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession("expired", CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
        // The expiry is checked first, so this is a plain refusal and not reuse: the active token stays valid
        var active = _tokens.Tokens.Single(t =>
            t.TokenHash == _tokenService.HashRefreshToken(login.RefreshToken)
        );
        Assert.False(active.IsRevoked());
        Assert.Equal(saves, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSessionWithNoUser()
    {
        // A token exists, but the login does not, so nothing can be issued
        var now = _time.GetUtcNow().UtcDateTime;
        var orphan = new RefreshToken(
            _tokenService.HashRefreshToken("orphan"),
            now,
            now.AddDays(30)
        );
        _tokens.CreateToken(orphan);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession("orphan", CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
        Assert.False(orphan.IsRevoked());
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RefreshSessionWithRevokedTokenAndConcurrentChange()
    {
        AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);
        await _service.RefreshSession(login.RefreshToken, CancellationToken.None);
        // The revoke-all that follows the reuse loses a race with another request
        _unitOfWork.ThrowOnSave = new ConcurrencyException("changed");

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.RefreshSession(login.RefreshToken, CancellationToken.None)
        );

        // The answer is the same refusal. This is the known limit written in authentication.md
        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
    }

    [Fact]
    public async Task Logout()
    {
        AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);

        await _service.Logout(login.RefreshToken, CancellationToken.None);

        var stored = Assert.Single(_tokens.Tokens);
        Assert.True(stored.IsRevoked());
        Assert.Equal(2, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task LogoutRevokesOnlyThePresentedToken()
    {
        AddUser();
        var deviceA = await _service.Login(Request(Username, Password), CancellationToken.None);
        var deviceB = await _service.Login(Request(Username, Password), CancellationToken.None);

        await _service.Logout(deviceA.RefreshToken, CancellationToken.None);

        var tokenA = _tokens.Tokens.Single(t =>
            t.TokenHash == _tokenService.HashRefreshToken(deviceA.RefreshToken)
        );
        var tokenB = _tokens.Tokens.Single(t =>
            t.TokenHash == _tokenService.HashRefreshToken(deviceB.RefreshToken)
        );
        Assert.True(tokenA.IsRevoked());
        Assert.False(tokenB.IsRevoked());
    }

    [Fact]
    public async Task LogoutWithUnknownToken()
    {
        AddUser();

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.Logout("unknown", CancellationToken.None)
        );

        Assert.Equal(AuthErrors.InvalidRefreshToken, exception.Message);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task LogoutTwiceKeepsTheFirstRevocation()
    {
        AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);
        await _service.Logout(login.RefreshToken, CancellationToken.None);
        var firstRevocation = Assert.Single(_tokens.Tokens).RevokedAt;

        // The second logout is not an error, and it does not move the time
        await _service.Logout(login.RefreshToken, CancellationToken.None);

        Assert.Equal(firstRevocation, Assert.Single(_tokens.Tokens).RevokedAt);
    }

    [Fact]
    public async Task LogoutWithConcurrentChange()
    {
        AddUser();
        var login = await _service.Login(Request(Username, Password), CancellationToken.None);
        // Another request changed the token first, for example a refresh, so this save is refused
        _unitOfWork.ThrowOnSave = new ConcurrencyException("changed");

        // The caller learns that the logout did not happen, so it is not turned into a refusal
        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _service.Logout(login.RefreshToken, CancellationToken.None)
        );
    }
}
