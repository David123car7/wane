namespace Wane.Application.Profiles;

/// <summary>The messages of the failures of the profile use cases, shown to the client.</summary>
public static class ProfileErrors
{
    /// <summary>The profile has a code and the client sent none or a different one.</summary>
    public const string WrongCode = "The profile code is missing or wrong.";

    /// <summary>No profile has this id.</summary>
    /// <param name="id">The id that was not found.</param>
    /// <returns>The message.</returns>
    public static string ProfileNotFound(Guid id) => $"The profile with id: {id} was not found.";

    /// <summary>Another profile has this name already.</summary>
    /// <param name="name">The name that is taken.</param>
    /// <returns>The message.</returns>
    public static string ProfileAlreadyExists(string name) =>
        $"There is already a profile with the name {name}.";
}
