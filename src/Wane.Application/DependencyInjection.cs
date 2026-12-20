using Microsoft.Extensions.DependencyInjection;
using Wane.Application.Auth;
using Wane.Application.Profiles;
using Wane.Application.Users;

namespace Wane.Application;

/// <summary>
/// Registration of the Application services, called by the host.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the Application services. They are scoped, so each request shares the same
    /// <c>DbContext</c> through the repositories and the unit of work.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, to allow chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<UserService>();
        services.AddScoped<AuthService>();
        services.AddScoped<ProfileService>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
