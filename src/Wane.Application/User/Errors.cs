namespace Wane.Application.User;

public static class Errors
{
    public static string UsernameAllreadyExists(string username) =>
        $"Username '{username}' is already taken.";
}
