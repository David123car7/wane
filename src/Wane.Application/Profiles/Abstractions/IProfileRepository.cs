using Wane.Domain.Entities;

namespace Wane.Application.Profiles.Abstractions;

/// <summary>
/// Reads and records <see cref="Profile"/> rows. It never saves: the unit of work does.
/// </summary>
public interface IProfileRepository
{
    /// <summary>Tells whether a profile has exactly this name.</summary>
    /// <param name="name">The name to look for.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns><c>true</c> if a profile has the name.</returns>
    public Task<bool> ProfileExists(string name, CancellationToken cancellationToken);

    /// <summary>Records a new profile, to be inserted by the next save.</summary>
    /// <param name="profile">The profile to add.</param>
    public void CreateProfile(Profile profile);

    /// <summary>Records the removal of a profile, to be deleted by the next save.</summary>
    /// <param name="profile">The profile to remove.</param>
    public void DeleteProfile(Profile profile);

    /// <summary>Gets a profile, tracked so that changes to it are saved.</summary>
    /// <param name="profileId">The id of the profile.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>The profile, or <c>null</c> if there is none with this id.</returns>
    public Task<Profile?> GetProfile(Guid profileId, CancellationToken cancellationToken);

    /// <summary>Gets every profile, ordered by name. The result is not tracked.</summary>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>The profiles, or an empty list if there are none.</returns>
    public Task<List<Profile>> GetAllProfiles(CancellationToken cancellationToken);
}
