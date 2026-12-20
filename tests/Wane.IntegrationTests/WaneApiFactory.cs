namespace Wane.IntegrationTests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Respawn.Graph;
using Testcontainers.PostgreSql;
using Wane.Infrastructure.Persistence;

/// <summary>
/// Starts the real application against a PostgreSQL container. One instance is shared by every test
/// of the <see cref="IntegrationCollection"/>, so the container is started once per run.
/// </summary>
public class WaneApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>The username of the login the application creates at startup.</summary>
    public const string LoginUsername = "tester";

    /// <summary>The password of the login the application creates at startup.</summary>
    public const string LoginPassword = "test-password-123";

    private const string DbName = "wane-test";
    private const string DbUsername = "wane";
    private const string DbPassword = "wane-test-password";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17")
        .WithDatabase(DbName)
        .WithUsername(DbUsername)
        .WithPassword(DbPassword)
        .Build();

    private Respawner _respawner = null!;

    /// <summary>Starts the container and applies the migrations, so the tables exist before the application starts.</summary>
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<WaneDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        await using var context = new WaneDbContext(options);
        await context.Database.MigrateAsync();

        // The users table is kept, because the login is created only when the application starts.
        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                TablesToIgnore = [new Table("__EFMigrationsHistory"), new Table("users")],
            }
        );
    }

    /// <summary>
    /// Deletes the rows of every table except <c>users</c> and the migration history.
    /// Test classes call it before each test, so one test never sees the data of another.
    /// A test that changes the login must put it back, because this does not.
    /// </summary>
    public async Task ResetDatabase()
    {
        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    /// <summary>Gives the application the settings it needs at startup: the database, the signing key and the first login.</summary>
    /// <param name="builder">The host builder of the application.</param>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:Host", _postgres.Hostname);
        builder.UseSetting("Database:Port", _postgres.GetMappedPublicPort(5432).ToString());
        builder.UseSetting("Database:DbName", DbName);
        builder.UseSetting("Database:Username", DbUsername);
        builder.UseSetting("Database:Password", DbPassword);
        builder.UseSetting("Token:SigningKey", new string('k', 64));
        builder.UseSetting("WANE_USERNAME", LoginUsername);
        builder.UseSetting("WANE_PASSWORD", LoginPassword);
    }

    /// <summary>Stops the application and removes the container.</summary>
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
