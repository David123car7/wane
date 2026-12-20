namespace Wane.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Wane.Application.Auth;
using Wane.Application.Auth.Dtos;

/// <summary>The full request flow of <c>AuthController</c>, against a real PostgreSQL.</summary>
[Collection(IntegrationCollection.Name)]
public class AuthTests(WaneApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetDatabase();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<string?> Detail(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("detail").GetString();
    }

    [Fact]
    public async Task HealthIsOpen()
    {
        var response = await _client.GetAsync("/auth/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task LoginReturnsBothTokens()
    {
        var tokens = await _client.Login();

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
    }

    [Fact]
    public async Task LoginResponseIsNeverCached()
    {
        var response = await _client.PostAsJsonAsync(
            "/auth/login",
            new { username = WaneApiFactory.LoginUsername, password = WaneApiFactory.LoginPassword }
        );

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task LoginWithWrongPasswordAndWrongUsernameGiveTheSameError()
    {
        var wrongPassword = await _client.PostAsJsonAsync(
            "/auth/login",
            new { username = WaneApiFactory.LoginUsername, password = "wrong-password-123" }
        );
        var wrongUsername = await _client.PostAsJsonAsync(
            "/auth/login",
            new { username = "nobody", password = WaneApiFactory.LoginPassword }
        );

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongUsername.StatusCode);
        Assert.Equal(AuthErrors.InvalidLogin, await Detail(wrongPassword));
        Assert.Equal(AuthErrors.InvalidLogin, await Detail(wrongUsername));
    }

    [Theory]
    [InlineData("""{ "password": "some-password-123" }""")]
    [InlineData("""{ "username": "tester" }""")]
    [InlineData("""{}""")]
    public async Task LoginWithMissingFieldIsBadRequest(string body)
    {
        var response = await _client.PostAsync(
            "/auth/login",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefreshReturnsANewPair()
    {
        var first = await _client.Login();

        var response = await _client.Refresh(first.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var second = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.False(string.IsNullOrWhiteSpace(second.AccessToken));
    }

    [Fact]
    public async Task RefreshWithUnknownTokenIsUnauthorized()
    {
        var response = await _client.Refresh("not-a-real-token");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(AuthErrors.InvalidRefreshToken, await Detail(response));
    }

    [Fact]
    public async Task ReusingARotatedTokenRevokesEveryToken()
    {
        var first = await _client.Login();
        var otherDevice = await _client.Login();
        var second = (
            await (await _client.Refresh(first.RefreshToken)).Content.ReadFromJsonAsync<AuthResponse>()
        )!;

        var reuse = await _client.Refresh(first.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await _client.Refresh(second.RefreshToken)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await _client.Refresh(otherDevice.RefreshToken)).StatusCode
        );
    }

    [Fact]
    public async Task LogoutRevokesTheRefreshToken()
    {
        var tokens = await _client.Login();

        var logout = await _client.Logout(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await _client.Refresh(tokens.RefreshToken)).StatusCode
        );
    }

    [Fact]
    public async Task LogoutOnlyEndsThatDevice()
    {
        var phone = await _client.Login();
        var laptop = await _client.Login();

        await _client.Logout(phone.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, (await _client.Refresh(laptop.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task LogoutTwiceIsNotAnError()
    {
        var tokens = await _client.Login();
        await _client.Logout(tokens.RefreshToken);

        var again = await _client.Logout(tokens.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task ProtectedRouteWithoutTokenIsUnauthorized()
    {
        var response = await _client.PatchAsJsonAsync("/user", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedRouteWithGarbageTokenIsUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, "/user")
        {
            Content = JsonContent.Create(new { }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "garbage");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedRouteAcceptsTheAccessTokenFromLogin()
    {
        var tokens = await _client.Login();
        using var request = new HttpRequestMessage(HttpMethod.Patch, "/user")
        {
            Content = JsonContent.Create(new { }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
