namespace Wane.IntegrationTests;

using System.Net.Http.Json;
using Wane.Application.Auth.Dtos;

/// <summary>Calls of the auth routes shared by the integration tests.</summary>
public static class AuthClientExtensions
{
    /// <summary>Logs in with the login the application creates at startup.</summary>
    /// <param name="client">The client of the test application.</param>
    /// <returns>The access token and the refresh token.</returns>
    public static async Task<AuthResponse> Login(this HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = WaneApiFactory.LoginUsername, password = WaneApiFactory.LoginPassword }
        );
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    /// <summary>Calls <c>POST /auth/refresh</c> with the given refresh token.</summary>
    /// <param name="client">The client of the test application.</param>
    /// <param name="refreshToken">The refresh token to present.</param>
    /// <returns>The raw response.</returns>
    public static Task<HttpResponseMessage> Refresh(this HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/auth/refresh", new { refreshToken });

    /// <summary>Calls <c>POST /auth/logout</c> with the given refresh token.</summary>
    /// <param name="client">The client of the test application.</param>
    /// <param name="refreshToken">The refresh token to revoke.</param>
    /// <returns>The raw response.</returns>
    public static Task<HttpResponseMessage> Logout(this HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/auth/logout", new { refreshToken });
}
