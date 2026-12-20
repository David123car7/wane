using Wane.Domain.Entities;

namespace Wane.Application.Profiles.Dtos;

/// <summary>What a client gets back after a profile is created.</summary>
/// <param name="ProfileId">The id of the profile.</param>
/// <param name="Name">The name of the profile.</param>
/// <param name="CreatedAt">When the profile was created, in UTC.</param>
public record ProfileCreatedResponse(Guid ProfileId, string Name, DateTime CreatedAt);

/// <summary>What a client gets back after a profile is changed.</summary>
/// <param name="ProfileId">The id of the profile.</param>
/// <param name="Name">The name of the profile.</param>
/// <param name="UpdatedAt">When the profile was last changed, in UTC. Empty if it never was.</param>
public record ProfileUpdatedAtResponse(Guid ProfileId, string Name, DateTime? UpdatedAt);

/// <summary>A profile in the list. It never holds the code, only whether there is one.</summary>
/// <param name="ProfileId">The id of the profile.</param>
/// <param name="Name">The name of the profile.</param>
/// <param name="HasCode"><c>true</c> if the profile is guarded by a code, so the client knows to ask for it.</param>
public record ProfileResponse(Guid ProfileId, string Name, bool HasCode);

/// <summary>Maps a <see cref="Profile"/> to its responses. The code is never part of a response.</summary>
public static class ProfileMappings
{
    /// <summary>Maps the profile to the response of a creation.</summary>
    /// <param name="profile">The profile to map.</param>
    /// <returns>The response.</returns>
    public static ProfileCreatedResponse ToCreatedResponse(this Profile profile)
    {
        return new ProfileCreatedResponse(profile.Id, profile.Name, profile.CreatedAt);
    }

    /// <summary>Maps the profile to the response of a change.</summary>
    /// <param name="profile">The profile to map.</param>
    /// <returns>The response.</returns>
    public static ProfileUpdatedAtResponse ToUpdatedResponse(this Profile profile)
    {
        return new ProfileUpdatedAtResponse(profile.Id, profile.Name, profile.UpdatedAt);
    }

    /// <summary>Maps the profile to its entry in the list.</summary>
    /// <param name="profile">The profile to map.</param>
    /// <returns>The response.</returns>
    public static ProfileResponse ToResponse(this Profile profile)
    {
        return new ProfileResponse(profile.Id, profile.Name, profile.Code != null);
    }
}
