using System.ComponentModel.DataAnnotations;

namespace Wane.Application.Auth.Dtos;

/// <summary>The refresh token a client sends to refresh its session or to log out.</summary>
public record RefreshTokenRequest
{
    /// <summary>
    /// The longest refresh token the request accepts. A real token is 43 characters, so this only
    /// stops a huge value from reaching the hash step.
    /// </summary>
    public const int RefreshTokenMaxLength = 256;

    /// <summary>The refresh token the client holds.</summary>
    [Required, StringLength(RefreshTokenMaxLength)]
    public required string RefreshToken { get; init; }
}
