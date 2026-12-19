namespace Wane.Application.Users;

/// <summary>The messages of the errors raised by <see cref="UserService"/>.</summary>
public static class UserErrors
{
    /// <summary>A login was created already, and an instance has only one.</summary>
    public const string UserAlreadyCreated = "A user has already been created";

    /// <summary>There is no login to read or change yet.</summary>
    public const string UserNotFound = "No user has been created yet";
}
