namespace Wane.Domain.Tests.Entities;

using Wane.Domain.Entities;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateValidUser()
    {
        var user = new User("anna", "some-hash", Now);
        Assert.Equal("anna", user.Username);
        Assert.Equal("some-hash", user.Password);
        Assert.Equal(Now, user.CreatedAt);
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Null(user.UpdatedAt);
    }

    [Theory]
    [InlineData(User.UsernameMinLength)]
    [InlineData(User.UsernameMaxLength)]
    public void CreateUserWithValidUsernameLength(int length)
    {
        var username = new string('c', length);
        var user = new User(username, "some-hash", Now);
        Assert.Equal(username, user.Username);
    }

    [Theory]
    [InlineData(User.PasswordHashMaxLength)]
    public void CreateUserWithValidPasswordLength(int length)
    {
        var password = new string('c', length);
        var user = new User("anna", password, Now);
        Assert.Equal(password, user.Password);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("anna kazzio")]
    [InlineData("annã")]
    [InlineData("anna!")]
    [InlineData("anna_1")]
    public void CreateUserWithInvalidUsername(string username)
    {
        Assert.Throws<ArgumentException>(() => new User(username, "some-hash", Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateUserWithInvalidPassword(string password)
    {
        Assert.Throws<ArgumentException>(() => new User("anna", password, Now));
    }

    [Theory]
    [InlineData(User.UsernameMinLength - 1)]
    [InlineData(User.UsernameMaxLength + 1)]
    public void CreateUserWithInvalidUsernameLength(int length)
    {
        var username = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => new User(username, "some-hash", Now));
    }

    [Theory]
    [InlineData(User.PasswordHashMaxLength + 1)]
    public void CreateUserWithInvalidPasswordLength(int length)
    {
        var password = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => new User("anna", password, Now));
    }

    [Theory]
    [InlineData(User.UsernameMinLength)]
    [InlineData(User.UsernameMaxLength)]
    public void SetValidUsername(int length)
    {
        var user = new User("anna", "some-hash", Now);
        var username = new string('c', length);
        user.SetUsername(username, Now);
        Assert.Equal(username, user.Username);
        Assert.Equal(Now, user.UpdatedAt);
    }

    [Fact]
    public void SetValidPassword()
    {
        var user = new User("anna", "some-hash", Now);
        user.SetPassword("other-hash", Now);
        Assert.Equal("other-hash", user.Password);
        Assert.Equal(Now, user.UpdatedAt);
    }

    [Theory]
    [InlineData(User.PasswordHashMaxLength)]
    public void SetValidPasswordLength(int length)
    {
        var user = new User("anna", "some-hash", Now);
        var password = new string('c', length);
        user.SetPassword(password, Now);
        Assert.Equal(password, user.Password);
        Assert.Equal(Now, user.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("anna kazzio")]
    [InlineData("annã")]
    [InlineData("anna!")]
    [InlineData("anna_1")]
    public void SetInvalidUsername(string username)
    {
        var user = new User("anna", "some-hash", Now);
        Assert.Throws<ArgumentException>(() => user.SetUsername(username, Now));
        Assert.Equal("anna", user.Username);
        Assert.Null(user.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void SetInvalidPassword(string password)
    {
        var user = new User("anna", "some-hash", Now);
        Assert.Throws<ArgumentException>(() => user.SetPassword(password, Now));
        Assert.Equal("some-hash", user.Password);
        Assert.Null(user.UpdatedAt);
    }

    [Theory]
    [InlineData(User.UsernameMinLength - 1)]
    [InlineData(User.UsernameMaxLength + 1)]
    public void SetUsernameWithInvalidLength(int length)
    {
        var user = new User("anna", "some-hash", Now);
        var username = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => user.SetUsername(username, Now));
        Assert.Equal("anna", user.Username);
        Assert.Null(user.UpdatedAt);
    }

    [Theory]
    [InlineData(User.PasswordHashMaxLength + 1)]
    public void SetPasswordWithInvalidLength(int length)
    {
        var user = new User("anna", "some-hash", Now);
        var password = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => user.SetPassword(password, Now));
        Assert.Equal("some-hash", user.Password);
        Assert.Null(user.UpdatedAt);
    }

    [Theory]
    [InlineData(User.PasswordMinLength)]
    [InlineData(User.PasswordMaxLength)]
    public void ValidatePasswordWithValidLength(int length)
    {
        var password = new string('c', length);
        var exception = Record.Exception(() => User.ValidatePassword(password));
        Assert.Null(exception);
    }

    [Theory]
    [InlineData(User.PasswordMinLength - 1)]
    [InlineData(User.PasswordMaxLength + 1)]
    public void ValidatePasswordWithInvalidLength(int length)
    {
        var password = new string('c', length);
        Assert.Throws<ArgumentOutOfRangeException>(() => User.ValidatePassword(password));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("        ")]
    public void ValidatePasswordWithBlankPassword(string password)
    {
        Assert.Throws<ArgumentException>(() => User.ValidatePassword(password));
    }
}
