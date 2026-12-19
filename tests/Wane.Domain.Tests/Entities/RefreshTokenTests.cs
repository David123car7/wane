namespace Wane.Domain.Tests.Entities;

using Wane.Domain.Entities;

public class RefreshTokenTests
{
    private static readonly string ValidHash = new('a', RefreshToken.HashLength);

    /// <summary>A fixed current time, so no test depends on the clock.</summary>
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static DateTime InThirtyDays() => Now.AddDays(30);

    /// <summary>Creates a token that was made 31 days ago and expired 1 day ago, as seen from <see cref="Now"/>.</summary>
    private static RefreshToken CreateExpiredToken() =>
        new(ValidHash, Now.AddDays(-31), Now.AddDays(-1));

    [Fact]
    public void CreateValidRefreshToken()
    {
        var expiresAt = InThirtyDays();

        var token = new RefreshToken(ValidHash, Now, expiresAt);

        Assert.Equal(ValidHash, token.TokenHash);
        Assert.NotEqual(Guid.Empty, token.Id);
        Assert.Equal(Now, token.CreatedAt);
        Assert.Equal(expiresAt, token.ExpiresAt);
        Assert.Null(token.RevokedAt);
        Assert.False(token.IsRevoked());
        Assert.False(token.IsExpired(Now));
        Assert.True(token.IsActive(Now));
    }

    [Fact]
    public void CreateRefreshTokenConvertsTheExpiryToUtc()
    {
        var utc = InThirtyDays();

        var token = new RefreshToken(ValidHash, Now, utc.ToLocalTime());

        Assert.Equal(DateTimeKind.Utc, token.ExpiresAt.Kind);
        Assert.Equal(utc, token.ExpiresAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateRefreshTokenWithBlankHash(string hash)
    {
        Assert.Throws<ArgumentException>(() => new RefreshToken(hash, Now, InThirtyDays()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(RefreshToken.HashLength - 1)]
    [InlineData(RefreshToken.HashLength + 1)]
    public void CreateRefreshTokenWithInvalidHashLength(int length)
    {
        var hash = new string('a', length);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RefreshToken(hash, Now, InThirtyDays())
        );
    }

    [Fact]
    public void CreateRefreshTokenWithExpiryInThePast()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RefreshToken(ValidHash, Now, Now.AddMinutes(-1))
        );
    }

    [Fact]
    public void CreateRefreshTokenWithDefaultExpiry()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RefreshToken(ValidHash, Now, default)
        );
    }

    [Fact]
    public void SetRevokedAtMarksItAsRevoked()
    {
        var token = new RefreshToken(ValidHash, Now, InThirtyDays());

        token.SetRevokedAt(Now);

        Assert.Equal(Now, token.RevokedAt);
        Assert.True(token.IsRevoked());
        Assert.False(token.IsExpired(Now));
        Assert.False(token.IsActive(Now));
    }

    [Fact]
    public void SetRevokedAtTwiceKeepsTheFirstTime()
    {
        var token = new RefreshToken(ValidHash, Now, InThirtyDays());
        token.SetRevokedAt(Now);

        token.SetRevokedAt(Now.AddMinutes(1));

        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public void ExpiredTokenIsNotActive()
    {
        var token = CreateExpiredToken();

        Assert.True(token.IsExpired(Now));
        Assert.False(token.IsRevoked());
        Assert.False(token.IsActive(Now));
    }

    [Fact]
    public void RevokedAndExpiredTokenIsNotActive()
    {
        var token = CreateExpiredToken();

        token.SetRevokedAt(Now);

        Assert.True(token.IsExpired(Now));
        Assert.True(token.IsRevoked());
        Assert.False(token.IsActive(Now));
    }

    [Fact]
    public void TokenIsExpiredOnlyAfterTheExpiryTime()
    {
        var expiresAt = InThirtyDays();
        var token = new RefreshToken(ValidHash, Now, expiresAt);

        Assert.False(token.IsExpired(expiresAt));
        Assert.True(token.IsExpired(expiresAt.AddTicks(1)));
    }
}
