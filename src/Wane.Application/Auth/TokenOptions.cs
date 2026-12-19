using System.ComponentModel.DataAnnotations;

namespace Wane.Application.Auth;

/// <summary>
/// Settings of the login tokens, bound from the <c>Token</c> configuration section
/// and validated at startup.
/// </summary>
public class TokenOptions
{
    /// <summary>
    /// The issuer (<c>iss</c>) written in every access token. The host accepts only tokens with this issuer.
    /// </summary>
    public const string Issuer = "wane";

    /// <summary>
    /// The audience (<c>aud</c>) written in every access token. The host accepts only tokens with this audience.
    /// </summary>
    public const string Audience = "wane";

    /// <summary>How long an access token is valid, in minutes, from 1 to 1440 (one day).</summary>
    [Range(1, 1440)]
    public int AccessTokenMinutes { get; set; }

    /// <summary>How long a refresh token is valid, in days, from 1 to 365.</summary>
    [Range(1, 365)]
    public int RefreshTokenDays { get; set; }

    /// <summary>
    /// The key that signs the access tokens, with at least 32 characters.
    /// A secret, never kept in committed files.
    /// </summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = "";
}
