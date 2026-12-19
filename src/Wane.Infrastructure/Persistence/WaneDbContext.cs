using Microsoft.EntityFrameworkCore;
using Wane.Domain.Entities;

namespace Wane.Infrastructure.Persistence;

/// <summary>
/// The EF Core context of Wane. The mapping of each entity lives in its own
/// <see cref="IEntityTypeConfiguration{TEntity}"/> and is applied from this assembly.
/// </summary>
public class WaneDbContext : DbContext
{
    /// <summary>The <c>users</c> table: the single login.</summary>
    public DbSet<User> Users { get; set; }

    /// <summary>The <c>profiles</c> table.</summary>
    public DbSet<Profile> Profiles { get; set; }

    /// <summary>The <c>tracks</c> table.</summary>
    public DbSet<Track> Tracks { get; set; }

    /// <summary>The <c>track_files</c> table: the audio files of the tracks.</summary>
    public DbSet<TrackFile> TrackFiles { get; set; }

    /// <summary>The <c>playlists</c> table.</summary>
    public DbSet<Playlist> Playlists { get; set; }

    /// <summary>The table that links the playlists to their tracks.</summary>
    public DbSet<PlaylistTrack> PlaylistTracks { get; set; }

    /// <summary>The <c>refresh_tokens</c> table: the hashes of the refresh tokens, revoked ones included.</summary>
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    /// <summary>Creates the context with the given options.</summary>
    /// <param name="options">The options that configure the context, such as the database provider.</param>
    public WaneDbContext(DbContextOptions<WaneDbContext> options)
        : base(options) { }

    /// <summary>Applies every entity configuration found in this assembly.</summary>
    /// <param name="builder">The builder used to define the model.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(WaneDbContext).Assembly);
    }
}
