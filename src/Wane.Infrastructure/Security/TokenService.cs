using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Wane.Application.Auth;
using Wane.Application.Auth.Abstractions;

namespace Wane.Infrastructure.Security;

/// <summary>
/// Makes the login tokens. An access token is a JWT signed with HMAC SHA-256 and the signing key of
/// <see cref="TokenOptions"/>. A refresh token is 32 random bytes written in Base64Url, and only its
/// SHA-256 hash, in hexadecimal, is ever stored.
/// </summary>
/// <param name="tokenOptions">The validated token settings: the key and the lifetimes.</param>
public class TokenService(IOptions<TokenOptions> tokenOptions) : ITokenService
{
    private const int RefreshTokenBytes = 32;

    private static readonly JsonWebTokenHandler Handler = new();

    private readonly SigningCredentials _credentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenOptions.Value.SigningKey)),
        SecurityAlgorithms.HmacSha256
    );

    /// <inheritdoc />
    public string CreateAccessToken(Guid userId, string username, DateTime currentTime)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
                new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                    new Claim(JwtRegisteredClaimNames.Name, username),
                }
            ),
            Issuer = TokenOptions.Issuer,
            Audience = TokenOptions.Audience,
            IssuedAt = currentTime,
            Expires = currentTime.AddMinutes(tokenOptions.Value.AccessTokenMinutes),
            SigningCredentials = _credentials,
        };
        return Handler.CreateToken(descriptor);
    }

    /// <inheritdoc />
    public GeneratedRefreshToken GenerateRefreshToken(DateTime currentTime)
    {
        string token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        return new GeneratedRefreshToken(
            token,
            HashRefreshToken(token),
            currentTime.AddDays(tokenOptions.Value.RefreshTokenDays)
        );
    }

    /// <inheritdoc />
    public string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
