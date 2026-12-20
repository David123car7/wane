using Wane.Domain.Common;

namespace Wane.Domain.Entities;

/// <summary>
/// A profile of a <see cref="User"/>. It has a name and an optional security code,
/// and it owns the playlists.
/// </summary>
public class Profile
{
    /// <summary>Maximum length of a profile name.</summary>
    public const int NameMaxLength = 15;

    /// <summary>Minimum length of a profile name.</summary>
    public const int NameMinLength = 3;

    /// <summary>Exact length of a profile code, when the profile has one.</summary>
    public const int CodeLength = 4;

    /// <summary>Unique identifier of the profile.</summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>Identifier of the user that owns the profile.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Display name of the profile. Required, unique, 3 to 15 characters.</summary>
    public string Name { get; private set; }

    /// <summary>Optional security code of the profile. When set, exactly 4 digits (0-9), stored as text.</summary>
    public string? Code { get; private set; }

    /// <summary>Moment the profile was created, in UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Moment the profile was last changed, in UTC. <c>null</c> if it was never changed.</summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>The playlists owned by the profile.</summary>
    public List<Playlist> Playlists { get; private set; } = [];

    /// <summary>The user that owns the profile.</summary>
    public User User { get; private set; } = null!;

    /// <summary>Creates a profile. The values are validated, and nothing is set if one is invalid.</summary>
    /// <param name="name">The display name. See <see cref="Name"/> for the rules.</param>
    /// <param name="code">The security code, or <c>null</c> for a profile without one. See <see cref="Code"/> for the rules.</param>
    /// <param name="userId">The identifier of the user that owns the profile.</param>
    /// <param name="createdAt">When the profile is created, in UTC. The current time.</param>
    /// <exception cref="ArgumentException">The name is blank, or the code is blank or has a character that is not a digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The name or the code has a length outside its limits.</exception>
    public Profile(string name, string? code, Guid userId, DateTime createdAt)
    {
        ValidateName(name);
        if (code != null)
        {
            ValidateCode(code);
        }

        Name = name;
        Code = code;
        UserId = userId;
        CreatedAt = createdAt;
    }

    /// <summary>Replaces the name and updates <see cref="UpdatedAt"/>. The old name is kept if the new one is invalid.</summary>
    /// <param name="name">The new display name. See <see cref="Name"/> for the rules.</param>
    /// <param name="updatedAt">When the profile is changed, in UTC. The current time.</param>
    /// <exception cref="ArgumentException">The value is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value has a length outside its limits.</exception>
    public void SetName(string name, DateTime updatedAt)
    {
        ValidateName(name);
        Name = name;
        UpdatedAt = updatedAt;
    }

    /// <summary>Replaces the code and updates <see cref="UpdatedAt"/>. The old code is kept if the new one is invalid.</summary>
    /// <param name="code">The new security code. See <see cref="Code"/> for the rules.</param>
    /// <param name="updatedAt">When the profile is changed, in UTC. The current time.</param>
    /// <exception cref="ArgumentException">The value is blank or has a character that is not a digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The value is not exactly <see cref="CodeLength"/> characters.</exception>
    public void SetCode(string code, DateTime updatedAt)
    {
        ValidateCode(code);
        Code = code;
        UpdatedAt = updatedAt;
    }

    /// <summary>Removes the code, so the profile no longer has one, and updates <see cref="UpdatedAt"/>. It also updates it when there was no code.</summary>
    /// <param name="updatedAt">When the profile is changed, in UTC. The current time.</param>
    public void RemoveCode(DateTime updatedAt)
    {
        Code = null;
        UpdatedAt = updatedAt;
    }

    private static void ValidateName(string name)
    {
        Guard.NotBlank(name);
        Guard.LengthBetween(name, NameMinLength, NameMaxLength);
    }

    private static void ValidateCode(string code)
    {
        Guard.NotBlank(code);
        Guard.ExactLength(code, CodeLength);
        Guard.OnlyDigits(code);
    }
}
