using Microsoft.Extensions.DependencyInjection;
using Wane.Api.ErrorHandling;

namespace Wane.Api;

/// <summary>
/// Registration of the Api services, called by the host.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the controllers, the <c>ProblemDetails</c> support and the global exception handler.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, to allow chaining.</returns>
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<ExceptionHandler>();

        return services;
    }
}
