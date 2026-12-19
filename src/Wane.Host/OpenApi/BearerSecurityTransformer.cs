using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Wane.Host.OpenApi;

/// <summary>
/// Adds the bearer security scheme to the OpenAPI document, so the documentation page lets the user
/// paste an access token and sends it on every request it makes.
/// </summary>
internal sealed class BearerSecurityTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeName = "Bearer";

    /// <summary>Declares the JWT bearer scheme and requires it on the whole document.</summary>
    /// <param name="document">The OpenAPI document being generated.</param>
    /// <param name="context">The context of the document.</param>
    /// <param name="cancellationToken">Token used to cancel the work.</param>
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "The access token from POST /auth/login.",
        };

        document.Security ??= [];
        document.Security.Add(
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SchemeName, document)] = [],
            }
        );

        return Task.CompletedTask;
    }
}
