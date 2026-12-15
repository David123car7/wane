namespace Wane.Domain.Tests.Entities;

using Wane.Domain.Entities;

public class RefreshTokenTests
{
    private static readonly string ValidHash = new('a', RefreshToken.HashLength);

    private static DateTime InThirtyDays() => DateTime.UtcNow.AddDays(30);

    /// <summary>Creates a token that is already expired, by letting a very short expiry pass.</summary>
    private static async Task<RefreshToken> CreateExpiredToken()
    {
        var token = new RefreshToken(ValidHash, DateTime.UtcNow.AddMilliseconds(50));
        await Task.Delay(200);
        return token;
    }

    [Fact]
    public void CreateValidRefreshToken()
    {
        var before = DateTime.UtcNow;
        var expiresAt = InThirtyDays();

        var token = new RefreshToken(ValidHash, expiresAt);

        Assert.Equal(ValidHash, token.TokenHash);
        Assert.NotEqual(Guid.Empty, token.Id);
        Assert.InRange(token.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(expiresAt, token.ExpiresAt);
        Assert.Null(token.RevokedAt);
        Assert.False(token.IsRevoked());
        Assert.False(token.IsExpired());
        Assert.True(token.IsActive());
    }

    [Fact]
    public void CreateRefreshTokenConvertsTheExpiryToUtc()
    {
        var utc = InThirtyDays();

        var token = new RefreshToken(ValidHash, utc.ToLocalTime());

        Assert.Equal(DateTimeKind.Utc, token.ExpiresAt.Kind);
        Assert.Equal(utc, token.ExpiresAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateRefreshTokenWithBlankHash(string hash)
    {
        Assert.Throws<ArgumentException>(() => new RefreshToken(hash, InThirtyDays()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(RefreshToken.HashLength - 1)]
    [InlineData(RefreshToken.HashLength + 1)]
    public void CreateRefreshTokenWithInvalidHashLength(int length)
    {
        var hash = new string('a', length);

        Assert.Throws<ArgumentOutOfRangeException>(() => new RefreshToken(hash, InThirtyDays()));
    }

    [Fact]
    public void CreateRefreshTokenWithExpiryInThePast()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RefreshToken(ValidHash, DateTime.UtcNow.AddMinutes(-1))
        );
    }

    [Fact]
    public void CreateRefreshTokenWithDefaultExpiry()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RefreshToken(ValidHash, default)
        );
    }

    [Fact]
    public void RevokeTokenMarksItAsRevoked()
    {
        var token = new RefreshToken(ValidHash, InThirtyDays());

        token.RevokeToken();

        Assert.NotNull(token.RevokedAt);
        Assert.True(token.IsRevoked());
        Assert.False(token.IsExpired());
        Assert.False(token.IsActive());
    }

    [Fact]
    public async Task RevokeTokenTwiceKeepsTheFirstTime()
    {
        var token = new RefreshToken(ValidHash, InThirtyDays());
        token.RevokeToken();
        var firstRevocation = token.RevokedAt;

        await Task.Delay(50);
        token.RevokeToken();

        Assert.Equal(firstRevocation, token.RevokedAt);
    }

    [Fact]
    public async Task ExpiredTokenIsNotActive()
    {
        var token = await CreateExpiredToken();

        Assert.True(token.IsExpired());
        Assert.False(token.IsRevoked());
        Assert.False(token.IsActive());
    }

    [Fact]
    public async Task RevokedAndExpiredTokenIsNotActive()
    {
        var token = await CreateExpiredToken();

        token.RevokeToken();

        Assert.True(token.IsExpired());
        Assert.True(token.IsRevoked());
        Assert.False(token.IsActive());
    }
}
