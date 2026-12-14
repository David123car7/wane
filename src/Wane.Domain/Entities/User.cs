namespace Wane.Domain.Entities;

using Wane.Domain.Common;

/// <summary>
/// An account of the platform. It has a username and a password, which must be stored hashed,
/// and it owns one or more profiles.
/// </summary>
public class User
{
    /// <summary>Minimum length of a username.</summary>
    public const int UsernameMinLength = 3;

    /// <summary>Maximum length of a username.</summary>
    public const int UsernameMaxLength = 30;

    /// <summary>Maximum length of the stored password hash.</summary>
    public const int PasswordMaxLength = 256;

    /// <summary>Unique identifier of the user.</summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>Name used to log in. Required, unique, 3 to 30 characters, letters and digits only.</summary>
    public string? Username { get; private set; }

    /// <summary>Hashed password of the user. Required, up to 256 characters. Never the plain text.</summary>
    public string? Password { get; private set; }

    /// <summary>Moment the user was created, in UTC.</summary>
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    /// <summary>Moment the user was last changed, in UTC. <c>null</c> if it was never changed.</summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>The profiles owned by the user.</summary>
    public List<Profile> Profiles { get; private set; } = [];

    /// <summary>Creates a user. Both values are validated, and nothing is set if one is invalid.</summary>
    /// <param name="username">The login name. See <see cref="Username"/> for the rules.</param>
    /// <param name="password">The password hash, never the plain text.</param>
    /// <exception cref="ArgumentException">A value is blank, or the username has a character that is not a letter or digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A value has a length outside its limits.</exception>
    public User(string username, string password)
    {
        ValidatePassword(password);
        ValidateUsername(username);

        Password = password;
        Username = username;
    }

    /// <summary>Replaces the password hash and updates <see cref="UpdatedAt"/>. The old hash is kept if the new one is invalid.</summary>
    /// <param name="password">The new password hash, never the plain text.</param>
    /// <exception cref="ArgumentException">The value is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value is longer than <see cref="PasswordMaxLength"/>.</exception>
    public void SetPassword(string password)
    {
        ValidatePassword(password);
        Password = password;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Replaces the username and updates <see cref="UpdatedAt"/>. The old name is kept if the new one is invalid.</summary>
    /// <param name="username">The new login name. See <see cref="Username"/> for the rules.</param>
    /// <exception cref="ArgumentException">The value is blank, or has a character that is not a letter or digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value has a length outside its limits.</exception>
    public void SetUsername(string username)
    {
        ValidateUsername(username);
        Username = username;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void ValidateUsername(string username)
    {
        Guard.NotBlank(username);
        Guard.LengthBetween(username, UsernameMinLength, UsernameMaxLength);
        Guard.OnlyLettersAndDigits(username);
    }

    private static void ValidatePassword(string password)
    {
        Guard.NotBlank(password);
        Guard.MaxLength(password, PasswordMaxLength);
    }
}
