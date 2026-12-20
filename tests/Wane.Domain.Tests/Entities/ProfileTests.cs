namespace Wane.Domain.Tests.Entities;

using Wane.Domain.Entities;

public class ProfileTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void CreateValidProfile()
    {
        var profile = new Profile("anna", "0042", UserId, Now);
        Assert.Equal("anna", profile.Name);
        Assert.Equal("0042", profile.Code);
        Assert.Equal(UserId, profile.UserId);
        Assert.Equal(Now, profile.CreatedAt);
        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Null(profile.UpdatedAt);
        Assert.Empty(profile.Playlists);
    }

    [Fact]
    public void CreateProfileWithoutCode()
    {
        var profile = new Profile("anna", null, UserId, Now);
        Assert.Null(profile.Code);
    }

    [Theory]
    [InlineData(Profile.NameMinLength)]
    [InlineData(Profile.NameMaxLength)]
    public void CreateProfileWithValidNameLength(int length)
    {
        var name = new string('c', length);
        var profile = new Profile(name, null, UserId, Now);
        Assert.Equal(name, profile.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void CreateProfileWithBlankName(string name)
    {
        Assert.Throws<ArgumentException>(() => new Profile(name, null, UserId, Now));
    }

    [Theory]
    [InlineData(Profile.NameMinLength - 1)]
    [InlineData(Profile.NameMaxLength + 1)]
    public void CreateProfileWithInvalidNameLength(int length)
    {
        var name = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Profile(name, null, UserId, Now));
    }

    [Theory]
    [InlineData("0000")]
    [InlineData("0042")]
    [InlineData("9999")]
    public void CreateProfileWithValidCode(string code)
    {
        var profile = new Profile("anna", code, UserId, Now);
        Assert.Equal(code, profile.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("    ")]
    [InlineData("abcd")]
    [InlineData("12a4")]
    [InlineData("12 4")]
    [InlineData("-123")]
    [InlineData("1.23")]
    [InlineData("١٢٣٤")]
    public void CreateProfileWithInvalidCode(string code)
    {
        Assert.Throws<ArgumentException>(() => new Profile("anna", code, UserId, Now));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("123")]
    [InlineData("12345")]
    public void CreateProfileWithInvalidCodeLength(string code)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Profile("anna", code, UserId, Now));
    }

    [Theory]
    [InlineData(Profile.NameMinLength)]
    [InlineData(Profile.NameMaxLength)]
    public void SetValidName(int length)
    {
        var profile = new Profile("anna", null, UserId, Now);
        var name = new string('c', length);
        var later = Now.AddHours(1);
        profile.SetName(name, later);
        Assert.Equal(name, profile.Name);
        Assert.Equal(later, profile.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void SetBlankName(string name)
    {
        var profile = new Profile("anna", null, UserId, Now);
        Assert.Throws<ArgumentException>(() => profile.SetName(name, Now));
        Assert.Equal("anna", profile.Name);
        Assert.Null(profile.UpdatedAt);
    }

    [Theory]
    [InlineData(Profile.NameMinLength - 1)]
    [InlineData(Profile.NameMaxLength + 1)]
    public void SetNameWithInvalidLength(int length)
    {
        var profile = new Profile("anna", null, UserId, Now);
        var name = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.SetName(name, Now));
        Assert.Equal("anna", profile.Name);
        Assert.Null(profile.UpdatedAt);
    }

    [Fact]
    public void SetValidCode()
    {
        var profile = new Profile("anna", null, UserId, Now);
        var later = Now.AddHours(1);
        profile.SetCode("0042", later);
        Assert.Equal("0042", profile.Code);
        Assert.Equal(later, profile.UpdatedAt);
    }

    [Fact]
    public void ReplaceCode()
    {
        var profile = new Profile("anna", "1111", UserId, Now);
        profile.SetCode("2222", Now);
        Assert.Equal("2222", profile.Code);
        Assert.Equal(Now, profile.UpdatedAt);
    }

    [Fact]
    public void RemoveCode()
    {
        var profile = new Profile("anna", "1111", UserId, Now);
        profile.RemoveCode(Now);
        Assert.Null(profile.Code);
        Assert.Equal(Now, profile.UpdatedAt);
    }

    [Fact]
    public void RemoveCodeWhenThereIsNone()
    {
        var profile = new Profile("anna", null, UserId, Now);
        profile.RemoveCode(Now);
        Assert.Null(profile.Code);
        Assert.Equal(Now, profile.UpdatedAt);
    }

    [Fact]
    public void SetCodeAfterRemovingIt()
    {
        var profile = new Profile("anna", "1111", UserId, Now);
        profile.RemoveCode(Now);
        profile.SetCode("2222", Now);
        Assert.Equal("2222", profile.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("    ")]
    [InlineData("abcd")]
    [InlineData("12a4")]
    [InlineData("١٢٣٤")]
    public void SetInvalidCode(string code)
    {
        var profile = new Profile("anna", "1111", UserId, Now);
        Assert.Throws<ArgumentException>(() => profile.SetCode(code, Now));
        Assert.Equal("1111", profile.Code);
        Assert.Null(profile.UpdatedAt);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("123")]
    [InlineData("12345")]
    public void SetCodeWithInvalidLength(string code)
    {
        var profile = new Profile("anna", "1111", UserId, Now);
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.SetCode(code, Now));
        Assert.Equal("1111", profile.Code);
        Assert.Null(profile.UpdatedAt);
    }
}
