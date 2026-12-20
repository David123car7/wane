namespace Wane.IntegrationTests;

using Microsoft.Extensions.DependencyInjection;
using Wane.Application.Common;
using Wane.Application.Common.Abstractions;
using Wane.Application.Users;
using Wane.Application.Users.Abstractions;
using Wane.Domain.Entities;

/// <summary>The rule that an instance has only one login, enforced by the service and by the database.</summary>
[Collection(IntegrationCollection.Name)]
public class SingleLoginTests(WaneApiFactory factory) : IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabase();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ServiceRefusesASecondLogin()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<UserService>();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateUser("second", "second-password-123")
        );

        Assert.Equal(UserErrors.UserAlreadyCreated, exception.Message);
    }

    [Fact]
    public async Task DatabaseRefusesASecondLoginEvenWithoutTheServiceCheck()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        // The repository adds the user with no check, as two simultaneous creates would after both saw an empty table.
        repository.CreateUser(new User("second", "not-a-real-hash", DateTime.UtcNow));

        await Assert.ThrowsAsync<ConflictException>(() => unitOfWork.SaveChanges());
    }

    [Fact]
    public async Task TheOriginalLoginSurvivesTheRefusedInsert()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            repository.CreateUser(new User("second", "not-a-real-hash", DateTime.UtcNow));
            await Assert.ThrowsAsync<ConflictException>(() => unitOfWork.SaveChanges());
        }

        var tokens = await factory.CreateClient().Login();

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
    }
}
