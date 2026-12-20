namespace Wane.Application.Tests.Fakes;

using Wane.Application.Profiles.Abstractions;
using Wane.Domain.Entities;

/// <summary>
/// An in-memory <see cref="IProfileRepository"/>: the <see cref="Profiles"/> list stands in for the database.
/// A test can add profiles to the list before the call, and read it afterwards to see what was stored.
/// </summary>
internal sealed class FakeProfileRepository : IProfileRepository
{
    public List<Profile> Profiles { get; } = [];

    public Task<bool> ProfileExists(string name, CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.Any(p => p.Name == name));

    public void CreateProfile(Profile profile) => Profiles.Add(profile);

    public void DeleteProfile(Profile profile) => Profiles.Remove(profile);

    public Task<Profile?> GetProfile(Guid profileId, CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.FirstOrDefault(p => p.Id == profileId));

    public Task<List<Profile>> GetAllProfiles(CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.OrderBy(p => p.Name).ToList());
}
