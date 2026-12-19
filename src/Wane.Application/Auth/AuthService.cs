using Wane.Application.Auth.Abstractions;
using Wane.Application.Auth.Dtos;
using Wane.Application.Common;
using Wane.Application.Common.Abstractions;
using Wane.Application.Users.Abstractions;
using Wane.Domain.Entities;

namespace Wane.Application.Auth;

/// <summary>
/// The login use cases: log in, refresh a session and log out. A login gives an access token and a
/// refresh token. A refresh token is used once: refreshing revokes it and issues a new one, and
/// presenting a revoked token again revokes every active token. Every failure is an
/// <see cref="UnauthorizedException"/> with a message that does not say what was wrong.
/// </summary>
public class AuthService
{
    private readonly IHasher _hasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service. The repositories and the unit of work share the context of the current request.</summary>
    /// <param name="hasher">Checks the password.</param>
    /// <param name="unitOfWork">Saves the changes of a use case.</param>
    /// <param name="tokenService">Makes and hashes the tokens.</param>
    /// <param name="refreshTokenRepository">Reads and records the refresh tokens.</param>
    /// <param name="userRepository">Reads the login.</param>
    /// <param name="timeProvider">The clock of the server, the only source of the current time.</param>
    public AuthService(
        IHasher hasher,
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        TimeProvider timeProvider
    )
    {
        _hasher = hasher;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _timeProvider = timeProvider;
    }

    /// <summary>Checks the username and the password and, if they are right, starts a session.</summary>
    /// <param name="loginRequest">The username and the plain password.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>An access token and a new refresh token.</returns>
    /// <exception cref="UnauthorizedException">There is no login, or the username or the password is wrong.</exception>
    public async Task<AuthResponse> Login(
        LoginRequest loginRequest,
        CancellationToken cancellationToken
    )
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var user =
            await _userRepository.GetUser(cancellationToken)
            ?? throw new UnauthorizedException(AuthErrors.InvalidLogin);

        if (loginRequest.Username != user.Username)
            throw new UnauthorizedException(AuthErrors.InvalidLogin);

        if (!_hasher.VerifyHash(user.Password, loginRequest.Password))
            throw new UnauthorizedException(AuthErrors.InvalidLogin);

        return await GenerateAuthTokens(user.Id, user.Username, now, cancellationToken);
    }

    /// <summary>
    /// Revokes the presented refresh token, which ends the session of that device. A token that was
    /// already revoked is left as it is, so logging out twice is not an error.
    /// </summary>
    /// <param name="refreshToken">The refresh token the client holds.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <exception cref="UnauthorizedException">No token matches.</exception>
    /// <exception cref="ConcurrencyException">The token was changed by another request, for example a refresh, after it was read.</exception>
    public async Task Logout(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = _tokenService.HashRefreshToken(refreshToken);
        var currentRefreshToken =
            await _refreshTokenRepository.GetRefreshToken(hash, cancellationToken)
            ?? throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);
        currentRefreshToken.SetRevokedAt(_timeProvider.GetUtcNow().UtcDateTime);
        await _unitOfWork.SaveChanges(cancellationToken);
    }

    /// <summary>
    /// Exchanges a refresh token for a new access token and a new refresh token, and revokes the one
    /// that was presented. An expired token is refused and nothing else happens. A revoked token means
    /// it was used before, so every active refresh token is revoked and the request is refused.
    /// </summary>
    /// <param name="refreshToken">The refresh token the client holds.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>A new access token and a new refresh token.</returns>
    /// <exception cref="UnauthorizedException">
    /// The token is unknown, expired or revoked, there is no login, or another request rotated the same token first.
    /// </exception>
    public async Task<AuthResponse> RefreshSession(
        string refreshToken,
        CancellationToken cancellationToken
    )
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var hash = _tokenService.HashRefreshToken(refreshToken);
        var currentRefreshToken =
            await _refreshTokenRepository.GetRefreshToken(hash, cancellationToken)
            ?? throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);

        if (currentRefreshToken.IsExpired(now))
            throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);

        if (currentRefreshToken.IsRevoked())
        {
            var activeTokens = await _refreshTokenRepository.GetActiveTokens(
                now,
                cancellationToken
            );

            foreach (var token in activeTokens)
                token.SetRevokedAt(now);

            try
            {
                await _unitOfWork.SaveChanges(cancellationToken);
            }
            catch (ConcurrencyException)
            {
                throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);
            }

            throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);
        }

        var user =
            await _userRepository.GetUser(cancellationToken)
            ?? throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);

        currentRefreshToken.SetRevokedAt(now);

        return await GenerateAuthTokens(user.Id, user.Username, now, cancellationToken);
    }

    // Makes the two tokens, records the new refresh token and saves everything the use case changed.
    private async Task<AuthResponse> GenerateAuthTokens(
        Guid userId,
        string username,
        DateTime currentTime,
        CancellationToken cancellationToken
    )
    {
        var accessToken = _tokenService.CreateAccessToken(userId, username, currentTime);
        var newRefreshToken = _tokenService.GenerateRefreshToken(currentTime);

        var refreshTokenEntity = new RefreshToken(
            newRefreshToken.Hash,
            currentTime,
            newRefreshToken.ExpiresAt
        );
        _refreshTokenRepository.CreateToken(refreshTokenEntity);

        try
        {
            await _unitOfWork.SaveChanges(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            throw new UnauthorizedException(AuthErrors.InvalidRefreshToken);
        }

        return new AuthResponse(accessToken, newRefreshToken.Token);
    }
}
