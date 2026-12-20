using System.ComponentModel.DataAnnotations;
using Wane.Domain.Entities;

namespace Wane.Application.Users.Dtos;

/// <summary>What a client sends to change the login. A field that is <c>null</c> is left as it is.</summary>
public record EditUserRequest
{
    /// <summary>The new username, or <c>null</c> to keep it.</summary>
    [MinLength(User.UsernameMinLength), StringLength(User.UsernameMaxLength)]
    public string? Username { get; init; }

    /// <summary>The new plain password, or <c>null</c> to keep it.</summary>
    [MinLength(User.PasswordMinLength), StringLength(User.PasswordMaxLength)]
    public string? Password { get; init; }
}
