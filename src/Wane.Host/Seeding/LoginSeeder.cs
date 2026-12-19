using Wane.Application.Common;
using Wane.Application.Users;
using Wane.Application.Users.Abstractions;

namespace Wane.Host.Seeding;

/// <summary>
/// Runs once at startup, before the server accepts requests. It creates the first login of the
/// instance when none exists, from the <c>WANE_USERNAME</c> and <c>WANE_PASSWORD</c> settings.
/// The username is required. If the password is not set, one is generated and written to the log
/// once, after the login is created.
/// </summary>
/// <param name="logger">The logger of the seeder.</param>
/// <param name="serviceScopeFactory">Creates the scope that holds the scoped services the seeding needs.</param>
/// <param name="configuration">Gives the <c>WANE_USERNAME</c> and <c>WANE_PASSWORD</c> settings.</param>
internal sealed class LoginSeeder(
    ILogger<LoginSeeder> logger,
    IServiceScopeFactory serviceScopeFactory,
    IConfiguration configuration
) : IHostedService
{
    /// <summary>
    /// Called by the host at startup. If a login exists, the settings are not read. Otherwise it
    /// creates the login from <c>WANE_USERNAME</c> and <c>WANE_PASSWORD</c>, and generates the
    /// password if it is not set. A generated password is the only password ever written to the
    /// log, and a password from the settings never is. If another instance creates the login at
    /// the same moment, the conflict is logged and counts as success, because the login exists
    /// either way, and the generated password is not logged since it was never stored. The host
    /// waits for it to finish, and any other exception thrown here stops the application.
    /// </summary>
    /// <param name="cancellationToken">Signals that the startup is being aborted.</param>
    /// <returns>A task that completes when the login exists.</returns>
    /// <exception cref="InvalidOperationException">No login exists and <c>WANE_USERNAME</c> is not set.</exception>
    /// <exception cref="ArgumentException">A setting is blank, or the username has a character that is not a letter or digit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The username or the password has a length outside its limits.</exception>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("{Service} is running.", nameof(LoginSeeder));
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        bool exists = await repository.AnyUserExists(cancellationToken);
        if (exists)
        {
            logger.LogInformation("A login already exists, nothing to seed.");
            return;
        }

        string? username = configuration["WANE_USERNAME"];
        string? password = configuration["WANE_PASSWORD"];
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new InvalidOperationException(
                "No login exists yet, and WANE_USERNAME is not set. Set it to the username of the first login."
            );
        }

        bool passwordGenerated = false;
        if (string.IsNullOrWhiteSpace(password))
        {
            password = PasswordGenerator.GeneratePassword();
            passwordGenerated = true;
        }

        var userService = scope.ServiceProvider.GetRequiredService<UserService>();

        try
        {
            await userService.CreateUser(username, password, cancellationToken);
        }
        catch (ConflictException)
        {
            logger.LogWarning("Another instance created the login, nothing to do");
            return;
        }

        logger.LogInformation("The user {Username} has been created", username);
        if (passwordGenerated)
            logger.LogWarning(
                "The generated password is {Password}. Save it, it will not be shown again",
                password
            );
    }

    /// <summary>
    /// Called by the host at shutdown. There is nothing to clean up.
    /// </summary>
    /// <param name="cancellationToken">Signals that the shutdown must not wait any longer.</param>
    /// <returns>A task that is already complete.</returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
