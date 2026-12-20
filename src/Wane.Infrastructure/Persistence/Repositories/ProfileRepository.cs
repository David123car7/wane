namespace Wane.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Wane.Application.Profiles.Abstractions;
using Wane.Domain.Entities;

/// <summary>
/// The EF Core implementation of <see cref="IProfileRepository"/>. It only reads and records, and the
/// unit of work saves.
/// </summary>
public class ProfileRepository : IProfileRepository
{
    private readonly WaneDbContext _context;

    /// <summary>Creates the repository on the context of the current request.</summary>
    /// <param name="dbContext">The database context.</param>
    public ProfileRepository(WaneDbContext dbContext)
    {
        _context = dbContext;
    }

    /// <inheritdoc />
    public void CreateProfile(Profile profile)
    {
        _context.Profiles.Add(profile);
    }

    /// <inheritdoc />
    public void DeleteProfile(Profile profile)
    {
        _context.Profiles.Remove(profile);
    }

    /// <inheritdoc />
    public Task<bool> ProfileExists(string name, CancellationToken cancellationToken) =>
        _context.Profiles.AnyAsync(p => p.Name == name, cancellationToken);

    /// <inheritdoc />
    public Task<Profile?> GetProfile(Guid profileId, CancellationToken cancellationToken) =>
        _context.Profiles.FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken);

    /// <inheritdoc />
    public Task<List<Profile>> GetAllProfiles(CancellationToken cancellationToken) =>
        _context.Profiles.AsNoTracking().OrderBy(p => p.Name).ToListAsync(cancellationToken);
}
