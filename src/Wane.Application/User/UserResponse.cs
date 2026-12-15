namespace Wane.Application.User;

using Wane.Domain.Entities;

public record UserCreatedResponse(Guid Id, string Name, DateTime CreatedAt);

public record UserUpdatedResponse(Guid Id, DateTime? UpdatedAt);

public static class UserMappings
{
    public static UserCreatedResponse ToCreatedResponse(this User user) =>
        new(user.Id, user.Username!, user.CreatedAt);

    public static UserUpdatedResponse ToUpdatedResponse(this User user) =>
        new(user.Id, user.UpdatedAt);
}
