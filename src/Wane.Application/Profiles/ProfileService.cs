using Wane.Application.Common;
using Wane.Application.Common.Abstractions;
using Wane.Application.Profiles.Abstractions;
using Wane.Application.Profiles.Dtos;
using Wane.Domain.Entities;

namespace Wane.Application.Profiles;

/// <summary>
/// The use cases of the profiles: create, edit, list and delete them, change their code, and check
/// the code a client sends. A profile name is unique, and a profile code is optional.
/// </summary>
public class ProfileService
{
    private readonly IProfileRepository _profileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service. The repository and the unit of work share the context of the current request.</summary>
    /// <param name="profileRepository">Reads and records the profiles.</param>
    /// <param name="unitOfWork">Saves the changes of a use case.</param>
    /// <param name="timeProvider">The clock of the server, the only source of the current time.</param>
    public ProfileService(
        IProfileRepository profileRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider
    )
    {
        _profileRepository = profileRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    /// <summary>Enters a profile: checks its code and gives back its id, which the client then sends with every request.</summary>
    /// <param name="profileId">The profile the client wants to enter.</param>
    /// <param name="code">The code sent by the client, or <c>null</c> if it sent none.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id of the profile.</returns>
    /// <exception cref="NotFoundException">The profile does not exist.</exception>
    /// <exception cref="ForbiddenException">The profile has a code and the client sent none or a different one.</exception>
    public async Task<Guid> EnterProfile(
        Guid profileId,
        string? code,
        CancellationToken cancellationToken
    )
    {
        await VerifyCode(profileId, code, cancellationToken);
        return profileId;
    }

    /// <summary>
    /// Checks the code sent by the client against the profile. A profile without a code accepts any
    /// request. It is the one check used by <see cref="EnterProfile"/> and by the filter that guards
    /// every profile request.
    /// </summary>
    /// <param name="profileId">The profile the client wants to use.</param>
    /// <param name="code">The code sent by the client, or <c>null</c> if it sent none.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <exception cref="NotFoundException">The profile does not exist.</exception>
    /// <exception cref="ForbiddenException">The profile has a code and the client sent none or a different one.</exception>
    public async Task VerifyCode(Guid profileId, string? code, CancellationToken cancellationToken)
    {
        var profile = await GetProfileOrThrow(profileId, cancellationToken);

        if (profile.Code == null)
            return;

        if (profile.Code != code)
            throw new ForbiddenException(ProfileErrors.WrongCode);
    }

    /// <summary>Creates a profile for a user.</summary>
    /// <param name="userId">The id of the user that owns the profile.</param>
    /// <param name="name">The display name. See <see cref="Profile.Name"/> for the rules.</param>
    /// <param name="code">The code, or <c>null</c> for a profile without one. See <see cref="Profile.Code"/> for the rules.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id, the name and the creation time of the new profile.</returns>
    /// <exception cref="ArgumentException">The name or the code breaks the rules of the <see cref="Profile"/> entity.</exception>
    /// <exception cref="ConflictException">A profile with the name exists already, also when another request created it first.</exception>
    public async Task<ProfileCreatedResponse> CreateProfile(
        Guid userId,
        string name,
        string? code,
        CancellationToken cancellationToken
    )
    {
        if (await _profileRepository.ProfileExists(name, cancellationToken))
            throw new ConflictException(ProfileErrors.ProfileAlreadyExists(name));

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var profile = new Profile(name, code, userId, now);
        _profileRepository.CreateProfile(profile);
        await _unitOfWork.SaveChanges(cancellationToken);
        return profile.ToCreatedResponse();
    }

    /// <summary>
    /// Changes the name, the code or both. A value that is <c>null</c> is left as it is. To remove
    /// the code use <see cref="RemoveProfileCode"/>.
    /// </summary>
    /// <param name="profileId">The profile to change.</param>
    /// <param name="name">The new name, or <c>null</c> to keep the current one.</param>
    /// <param name="code">The new code, or <c>null</c> to keep the current one.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id, the name and when the profile was last changed.</returns>
    /// <exception cref="NotFoundException">The profile does not exist.</exception>
    /// <exception cref="ArgumentException">The name or the code breaks the rules of the <see cref="Profile"/> entity.</exception>
    /// <exception cref="ConflictException">Another profile has the name already.</exception>
    public async Task<ProfileUpdatedAtResponse> EditProfile(
        Guid profileId,
        string? name,
        string? code,
        CancellationToken cancellationToken
    )
    {
        var profile = await GetProfileOrThrow(profileId, cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (name != null)
        {
            if (
                name != profile.Name
                && await _profileRepository.ProfileExists(name, cancellationToken)
            )
                throw new ConflictException(ProfileErrors.ProfileAlreadyExists(name));

            profile.SetName(name, now);
        }
        if (code != null)
            profile.SetCode(code, now);
        await _unitOfWork.SaveChanges(cancellationToken);
        return profile.ToUpdatedResponse();
    }

    /// <summary>Removes the code of a profile, so it can be used without one.</summary>
    /// <param name="profileId">The profile to change.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id, the name and when the profile was last changed.</returns>
    /// <exception cref="NotFoundException">The profile does not exist.</exception>
    public async Task<ProfileUpdatedAtResponse> RemoveProfileCode(
        Guid profileId,
        CancellationToken cancellationToken
    )
    {
        var profile = await GetProfileOrThrow(profileId, cancellationToken);
        profile.RemoveCode(_timeProvider.GetUtcNow().UtcDateTime);
        await _unitOfWork.SaveChanges(cancellationToken);
        return profile.ToUpdatedResponse();
    }

    /// <summary>Deletes a profile.</summary>
    /// <param name="profileId">The profile to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <exception cref="NotFoundException">The profile does not exist.</exception>
    public async Task DeleteProfile(Guid profileId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileOrThrow(profileId, cancellationToken);
        _profileRepository.DeleteProfile(profile);
        await _unitOfWork.SaveChanges(cancellationToken);
    }

    /// <summary>Lists every profile, ordered by name. The code is never part of the answer, only whether there is one.</summary>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id, the name and <c>HasCode</c> of each profile.</returns>
    public async Task<List<ProfileResponse>> ListAllProfiles(CancellationToken cancellationToken)
    {
        var profiles = await _profileRepository.GetAllProfiles(cancellationToken);
        return profiles.Select(p => p.ToResponse()).ToList();
    }

    private async Task<Profile> GetProfileOrThrow(
        Guid profileId,
        CancellationToken cancellationToken
    ) =>
        await _profileRepository.GetProfile(profileId, cancellationToken)
        ?? throw new NotFoundException(ProfileErrors.ProfileNotFound(profileId));
}
