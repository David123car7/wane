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
    public const int UsernameMaxLength = 14;

    /// <summary>Minimum length of a plain password, checked before it is hashed.</summary>
    public const int PasswordMinLength = 8;

    /// <summary>Maximum length of a plain password, checked before it is hashed.</summary>
    public const int PasswordMaxLength = 128;

    /// <summary>Maximum length of the stored password hash, the size of the column.</summary>
    public const int PasswordHashMaxLength = 256;

    /// <summary>Unique identifier of the user.</summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>Name used to log in. Required, unique, 3 to 14 characters, letters and digits only.</summary>
    public string Username { get; private set; }

    /// <summary>Hashed password of the user. Required, up to 256 characters. Never the plain text.</summary>
    public string Password { get; private set; }

    /// <summary>Moment the user was created, in UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Moment the user was last changed, in UTC. <c>null</c> if it was never changed.</summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>The profiles owned by the user.</summary>
    public List<Profile> Profiles { get; private set; } = [];

    /// <summary>Creates a user. Both values are validated, and nothing is set if one is invalid.</summary>
    /// <param name="username">The login name. See <see cref="Username"/> for the rules.</param>
    /// <param name="password">The password hash, never the plain text.</param>
    /// <param name="createdAt">When the user is created, in UTC. The current time.</param>
    /// <exception cref="ArgumentException">A value is blank, or the username has a character that is not a letter or digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A value has a length outside its limits.</exception>
    public User(string username, string password, DateTime createdAt)
    {
        ValidatePasswordHash(password);
        ValidateUsername(username);

        Password = password;
        Username = username;
        CreatedAt = createdAt;
    }

    /// <summary>Replaces the password hash and updates <see cref="UpdatedAt"/>. The old hash is kept if the new one is invalid.</summary>
    /// <param name="password">The new password hash, never the plain text.</param>
    /// <param name="updatedAt">When the user is changed, in UTC. The current time.</param>
    /// <exception cref="ArgumentException">The value is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value is longer than <see cref="PasswordHashMaxLength"/>.</exception>
    public void SetPassword(string password, DateTime updatedAt)
    {
        ValidatePasswordHash(password);
        Password = password;
        UpdatedAt = updatedAt;
    }

    /// <summary>Replaces the username and updates <see cref="UpdatedAt"/>. The old name is kept if the new one is invalid.</summary>
    /// <param name="username">The new login name. See <see cref="Username"/> for the rules.</param>
    /// <param name="updatedAt">When the user is changed, in UTC. The current time.</param>
    /// <exception cref="ArgumentException">The value is blank, or has a character that is not a letter or digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value has a length outside its limits.</exception>
    public void SetUsername(string username, DateTime updatedAt)
    {
        ValidateUsername(username);
        Username = username;
        UpdatedAt = updatedAt;
    }

    private static void ValidateUsername(string username)
    {
        Guard.NotBlank(username);
        Guard.LengthBetween(username, UsernameMinLength, UsernameMaxLength);
        Guard.OnlyLettersAndDigits(username);
    }

    /// <summary>
    /// Checks a plain password against the password policy. It is static because it runs before the
    /// password is hashed, when no user exists yet. Nothing is stored.
    /// </summary>
    /// <param name="password">The plain password, from <see cref="PasswordMinLength"/> to <see cref="PasswordMaxLength"/> characters.</param>
    /// <exception cref="ArgumentException">The value is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value has a length outside the limits.</exception>
    public static void ValidatePassword(string password)
    {
        Guard.NotBlank(password);
        Guard.LengthBetween(password, PasswordMinLength, PasswordMaxLength);
    }

    private static void ValidatePasswordHash(string passwordHash)
    {
        Guard.NotBlank(passwordHash);
        Guard.MaxLength(passwordHash, PasswordHashMaxLength);
    }
}
