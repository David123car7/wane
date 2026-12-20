namespace Wane.Application.Users.Dtos;

using Wane.Domain.Entities;

/// <summary>What a client gets back after the login is created.</summary>
/// <param name="Id">The id of the user.</param>
/// <param name="Name">The username.</param>
/// <param name="CreatedAt">When the user was created, in UTC.</param>
public record UserCreatedResponse(Guid Id, string Name, DateTime CreatedAt);

/// <summary>What a client gets back after the login is changed.</summary>
/// <param name="Id">The id of the user.</param>
/// <param name="UpdatedAt">When the user was last changed, in UTC. Empty if it never was.</param>
public record UserUpdatedResponse(Guid Id, DateTime? UpdatedAt);

/// <summary>Maps a <see cref="User"/> to its responses. The password hash is never part of a response.</summary>
public static class UserMappings
{
    /// <summary>Maps the user to the response of a creation.</summary>
    /// <param name="user">The user to map.</param>
    /// <returns>The response.</returns>
    public static UserCreatedResponse ToCreatedResponse(this User user) =>
        new(user.Id, user.Username, user.CreatedAt);

    /// <summary>Maps the user to the response of a change.</summary>
    /// <param name="user">The user to map.</param>
    /// <returns>The response.</returns>
    public static UserUpdatedResponse ToUpdatedResponse(this User user) =>
        new(user.Id, user.UpdatedAt);
}
