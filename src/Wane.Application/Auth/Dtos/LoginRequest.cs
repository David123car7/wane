using System.ComponentModel.DataAnnotations;
using Wane.Domain.Entities;

namespace Wane.Application.Auth.Dtos;

/// <summary>The credentials a client sends to log in.</summary>
public record LoginRequest
{
    /// <summary>The username of the login.</summary>
    [Required, StringLength(User.UsernameMaxLength)]
    public string? Username { get; init; }

    /// <summary>The plain password.</summary>
    [Required, StringLength(User.PasswordMaxLength)]
    public string? Password { get; init; }
}
