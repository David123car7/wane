namespace Wane.Application.Tests;

using Microsoft.Extensions.Time.Testing;
using Wane.Application.Common;
using Wane.Application.Profiles;
using Wane.Application.Tests.Fakes;
using Wane.Domain.Entities;

public class ProfileServiceTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    private readonly FakeTimeProvider _time = new();
    private readonly FakeProfileRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ProfileService _service;

    public ProfileServiceTests()
    {
        _service = new ProfileService(_repository, _unitOfWork, _time);
    }

    // Puts a profile in the fake repository, as if it was already stored
    private Profile AddProfile(string name = "anna", string? code = null)
    {
        var profile = new Profile(name, code, UserId, _time.GetUtcNow().UtcDateTime);
        _repository.CreateProfile(profile);
        return profile;
    }

    [Theory]
    [InlineData("anna", "0042")]
    [InlineData("anna", null)]
    public async Task CreateProfile(string name, string? code)
    {
        var response = await _service.CreateProfile(UserId, name, code, default);

        var stored = Assert.Single(_repository.Profiles);
        Assert.Equal(name, stored.Name);
        Assert.Equal(code, stored.Code);
        Assert.Equal(UserId, stored.UserId);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(stored.Id, response.ProfileId);
        Assert.Equal(name, response.Name);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, response.CreatedAt);
    }

    [Fact]
    public async Task CreateProfileWithNameTaken()
    {
        AddProfile("anna");

        await Assert.ThrowsAnyAsync<ConflictException>(() =>
            _service.CreateProfile(UserId, "anna", null, default)
        );

        Assert.Single(_repository.Profiles);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnop")]
    public async Task CreateProfileWithInvalidName(string name)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.CreateProfile(UserId, name, null, default)
        );

        Assert.Empty(_repository.Profiles);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abcd")]
    [InlineData("123")]
    [InlineData("12345")]
    public async Task CreateProfileWithInvalidCode(string code)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.CreateProfile(UserId, "anna", code, default)
        );

        Assert.Empty(_repository.Profiles);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditNameKeepsTheCode()
    {
        var profile = AddProfile("anna", "1111");
        _time.Advance(TimeSpan.FromHours(1));

        var response = await _service.EditProfile(profile.Id, "maria", null, default);

        Assert.Equal("maria", profile.Name);
        Assert.Equal("1111", profile.Code);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, profile.UpdatedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal("maria", response.Name);
        Assert.Equal(profile.UpdatedAt, response.UpdatedAt);
    }

    [Fact]
    public async Task EditCodeKeepsTheName()
    {
        var profile = AddProfile("anna", "1111");

        await _service.EditProfile(profile.Id, null, "2222", default);

        Assert.Equal("anna", profile.Name);
        Assert.Equal("2222", profile.Code);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditNameAndCode()
    {
        var profile = AddProfile("anna");

        await _service.EditProfile(profile.Id, "maria", "0042", default);

        Assert.Equal("maria", profile.Name);
        Assert.Equal("0042", profile.Code);
    }

    [Fact]
    public async Task EditCodeOfProfileWithoutOne()
    {
        var profile = AddProfile("anna");

        await _service.EditProfile(profile.Id, null, "0042", default);

        Assert.Equal("0042", profile.Code);
    }

    [Fact]
    public async Task EditNothingChangesNothing()
    {
        var profile = AddProfile("anna", "1111");

        await _service.EditProfile(profile.Id, null, null, default);

        Assert.Equal("anna", profile.Name);
        Assert.Equal("1111", profile.Code);
        Assert.Null(profile.UpdatedAt);
    }

    [Fact]
    public async Task EditNameToTheSameName()
    {
        var profile = AddProfile("anna");

        var response = await _service.EditProfile(profile.Id, "anna", null, default);

        Assert.Equal("anna", profile.Name);
        Assert.Equal("anna", response.Name);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditNameToOneTakenByAnotherProfile()
    {
        var profile = AddProfile("anna");
        AddProfile("maria");

        await Assert.ThrowsAnyAsync<ConflictException>(() =>
            _service.EditProfile(profile.Id, "maria", null, default)
        );

        Assert.Equal("anna", profile.Name);
        Assert.Null(profile.UpdatedAt);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnop")]
    public async Task EditWithInvalidName(string name)
    {
        var profile = AddProfile("anna");

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.EditProfile(profile.Id, name, null, default)
        );

        Assert.Equal("anna", profile.Name);
        Assert.Null(profile.UpdatedAt);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abcd")]
    [InlineData("123")]
    public async Task EditWithInvalidCode(string code)
    {
        var profile = AddProfile("anna", "1111");

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.EditProfile(profile.Id, null, code, default)
        );

        Assert.Equal("1111", profile.Code);
        Assert.Null(profile.UpdatedAt);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task EditUnknownProfile()
    {
        await Assert.ThrowsAnyAsync<NotFoundException>(() =>
            _service.EditProfile(Guid.CreateVersion7(), "maria", null, default)
        );

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RemoveProfileCode()
    {
        var profile = AddProfile("anna", "1111");
        _time.Advance(TimeSpan.FromHours(1));

        var response = await _service.RemoveProfileCode(profile.Id, default);

        Assert.Null(profile.Code);
        Assert.Equal("anna", profile.Name);
        Assert.Equal(_time.GetUtcNow().UtcDateTime, profile.UpdatedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(profile.UpdatedAt, response.UpdatedAt);
    }

    [Fact]
    public async Task RemoveProfileCodeOfProfileWithoutOne()
    {
        var profile = AddProfile("anna");

        await _service.RemoveProfileCode(profile.Id, default);

        Assert.Null(profile.Code);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RemoveCodeOfUnknownProfile()
    {
        await Assert.ThrowsAnyAsync<NotFoundException>(() =>
            _service.RemoveProfileCode(Guid.CreateVersion7(), default)
        );

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0042")]
    public async Task VerifyCodeOfProfileWithoutOneAcceptsAnything(string? code)
    {
        var profile = AddProfile("anna");

        var exception = await Record.ExceptionAsync(() =>
            _service.VerifyCode(profile.Id, code, default)
        );

        Assert.Null(exception);
    }

    [Fact]
    public async Task VerifyRightCode()
    {
        var profile = AddProfile("anna", "0042");

        var exception = await Record.ExceptionAsync(() =>
            _service.VerifyCode(profile.Id, "0042", default)
        );

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0043")]
    [InlineData("42")]
    [InlineData("00420")]
    public async Task VerifyWrongCode(string? code)
    {
        var profile = AddProfile("anna", "0042");

        await Assert.ThrowsAnyAsync<ForbiddenException>(() =>
            _service.VerifyCode(profile.Id, code, default)
        );
    }

    [Fact]
    public async Task VerifyCodeOfUnknownProfile()
    {
        await Assert.ThrowsAnyAsync<NotFoundException>(() =>
            _service.VerifyCode(Guid.CreateVersion7(), "0042", default)
        );
    }

    [Fact]
    public async Task EnterProfileReturnsItsId()
    {
        var profile = AddProfile("anna", "0042");

        var id = await _service.EnterProfile(profile.Id, "0042", default);

        Assert.Equal(profile.Id, id);
    }

    [Fact]
    public async Task EnterProfileWithoutCode()
    {
        var profile = AddProfile("anna");

        var id = await _service.EnterProfile(profile.Id, null, default);

        Assert.Equal(profile.Id, id);
    }

    [Fact]
    public async Task EnterProfileWithWrongCode()
    {
        var profile = AddProfile("anna", "0042");

        await Assert.ThrowsAnyAsync<ForbiddenException>(() =>
            _service.EnterProfile(profile.Id, "9999", default)
        );
    }

    [Fact]
    public async Task EnterUnknownProfile()
    {
        await Assert.ThrowsAnyAsync<NotFoundException>(() =>
            _service.EnterProfile(Guid.CreateVersion7(), null, default)
        );
    }

    [Fact]
    public async Task DeleteProfile()
    {
        var profile = AddProfile("anna");
        var other = AddProfile("maria");

        await _service.DeleteProfile(profile.Id, default);

        Assert.Equal(other, Assert.Single(_repository.Profiles));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task DeleteUnknownProfile()
    {
        AddProfile("anna");

        await Assert.ThrowsAnyAsync<NotFoundException>(() =>
            _service.DeleteProfile(Guid.CreateVersion7(), default)
        );

        Assert.Single(_repository.Profiles);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ListAllProfilesOrderedByNameWithHasCode()
    {
        AddProfile("maria", "1111");
        AddProfile("anna");

        var profiles = await _service.ListAllProfiles(default);

        Assert.Equal(2, profiles.Count);
        Assert.Equal("anna", profiles[0].Name);
        Assert.False(profiles[0].HasCode);
        Assert.Equal("maria", profiles[1].Name);
        Assert.True(profiles[1].HasCode);
    }

    [Fact]
    public async Task ListAllProfilesWhenThereAreNone()
    {
        var profiles = await _service.ListAllProfiles(default);

        Assert.Empty(profiles);
    }
}
