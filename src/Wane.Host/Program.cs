using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Wane.Api;
using Wane.Application;
using Wane.Application.Auth;
using Wane.Host.OpenApi;
using Wane.Host.Seeding;
using Wane.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddApi();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
// Every endpoint needs a valid access token unless it is marked with [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

// The access tokens are checked with the same key, issuer and audience that TokenService writes in them.
// The key comes from the validated TokenOptions, so it is never read from configuration by hand.
builder
    .Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<TokenOptions>>(
        (options, tokenOptions) =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = TokenOptions.Issuer,
                ValidAudience = TokenOptions.Audience,
                NameClaimType = JwtRegisteredClaimNames.Name,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(tokenOptions.Value.SigningKey)
                ),
            };
        }
    );

builder.Services.AddHostedService<LoginSeeder>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// The OpenAPI document and the Scalar page are served only in Development. The fallback policy would
// ask for a token, so both are anonymous, otherwise the page could not load.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.Run();

/// <summary>Makes the entry point visible to <c>WebApplicationFactory</c> in the integration tests.</summary>
public partial class Program;
