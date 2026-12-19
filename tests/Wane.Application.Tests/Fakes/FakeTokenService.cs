namespace Wane.Application.Tests.Fakes;

using Wane.Application.Auth.Abstractions;

/// <summary>
/// An <see cref="ITokenService"/> with predictable results. The access token shows who it was made for,
/// each refresh token is different, and the hash is the token padded to 64 characters, the length a
/// <c>RefreshToken</c> requires. The real service uses a random value and SHA-256.
/// </summary>
internal sealed class FakeTokenService : ITokenService
{
    private int _count;

    public string CreateAccessToken(Guid userId, string username, DateTime currentTime) =>
        $"access:{userId}:{username}";

    public GeneratedRefreshToken GenerateRefreshToken(DateTime currentTime)
    {
        var token = $"refresh-{++_count}";
        return new GeneratedRefreshToken(token, HashRefreshToken(token), currentTime.AddDays(30));
    }

    public string HashRefreshToken(string token) => token.PadRight(64, 'x');
}
