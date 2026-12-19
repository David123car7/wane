namespace Wane.Application.Auth.Dtos;

/// <summary>The tokens a client gets after a login or a refresh.</summary>
/// <param name="AccessToken">The JWT the client sends on every request.</param>
/// <param name="RefreshToken">The raw refresh token, shown once. Only its hash is stored.</param>
public record AuthResponse(string AccessToken, string RefreshToken);
