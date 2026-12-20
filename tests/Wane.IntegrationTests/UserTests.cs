namespace Wane.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Wane.Application.Auth.Dtos;
using Wane.Application.Users.Dtos;

/// <summary>The full request flow of <c>UserController</c>, against a real PostgreSQL.</summary>
[Collection(IntegrationCollection.Name)]
public class UserTests(WaneApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();

    // What the login is right now. The tests that change it update these, so DisposeAsync can put it back.
    private string _username = WaneApiFactory.LoginUsername;
    private string _password = WaneApiFactory.LoginPassword;

    public Task InitializeAsync() => factory.ResetDatabase();

    // The reset keeps the users table, so a test that changed the login must restore it.
    public async Task DisposeAsync()
    {
        if (_username == WaneApiFactory.LoginUsername && _password == WaneApiFactory.LoginPassword)
            return;

        var tokens = await LoginAs(_username, _password);
        var response = await Patch(
            tokens.AccessToken,
            new { username = WaneApiFactory.LoginUsername, password = WaneApiFactory.LoginPassword }
        );
        response.EnsureSuccessStatusCode();
    }

    private async Task<AuthResponse> LoginAs(string username, string password)
    {
        var response = await _client.PostAsJsonAsync("/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private Task<HttpResponseMessage> TryLogin(string username, string password) =>
        _client.PostAsJsonAsync("/auth/login", new { username, password });

    private Task<HttpResponseMessage> Patch(string accessToken, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Patch, "/user")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return _client.SendAsync(request);
    }

    [Fact]
    public async Task EditUsernameChangesTheLogin()
    {
        var tokens = await _client.Login();
        _username = "maria";

        var response = await Patch(tokens.AccessToken, new { username = "maria" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<UserUpdatedResponse>())!;
        Assert.NotNull(body.UpdatedAt);
        Assert.Equal(HttpStatusCode.OK, (await TryLogin("maria", _password)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await TryLogin(WaneApiFactory.LoginUsername, _password)).StatusCode
        );
    }

    [Fact]
    public async Task EditUsernameKeepsTheRefreshTokens()
    {
        var tokens = await _client.Login();
        _username = "maria";

        await Patch(tokens.AccessToken, new { username = "maria" });

        Assert.Equal(HttpStatusCode.OK, (await _client.Refresh(tokens.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task EditWithEmptyBodyChangesNothing()
    {
        var tokens = await _client.Login();

        var first = await Patch(tokens.AccessToken, new { });
        var second = await Patch(tokens.AccessToken, new { });

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        // The time of the last change is the same, so nothing was saved.
        var before = (await first.Content.ReadFromJsonAsync<UserUpdatedResponse>())!;
        var after = (await second.Content.ReadFromJsonAsync<UserUpdatedResponse>())!;
        Assert.Equal(before.UpdatedAt, after.UpdatedAt);
        Assert.Equal(
            HttpStatusCode.OK,
            (await TryLogin(WaneApiFactory.LoginUsername, WaneApiFactory.LoginPassword)).StatusCode
        );
    }

    [Fact]
    public async Task EditPasswordChangesTheLogin()
    {
        var tokens = await _client.Login();
        _password = "new-password-123";

        var response = await Patch(tokens.AccessToken, new { password = "new-password-123" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await TryLogin(_username, "new-password-123")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await TryLogin(_username, WaneApiFactory.LoginPassword)).StatusCode
        );
    }

    [Fact]
    public async Task EditPasswordRevokesEveryRefreshToken()
    {
        var phone = await _client.Login();
        var laptop = await _client.Login();
        _password = "new-password-123";

        await Patch(phone.AccessToken, new { password = "new-password-123" });

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(phone.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Refresh(laptop.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task EditPasswordDoesNotRevokeTheAccessToken()
    {
        var tokens = await _client.Login();
        _password = "new-password-123";
        await Patch(tokens.AccessToken, new { password = "new-password-123" });

        // Documented in authentication.md: an access token ends by expiry, not by a password change.
        var response = await Patch(tokens.AccessToken, new { });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("""{ "username": "abcdefghijklmno" }""")] // 15 characters, one over the limit
    [InlineData("""{ "password": "short" }""")]
    [InlineData("""{ "username": "ab" }""")]
    [InlineData("""{ "username": "an na" }""")]
    [InlineData("""{ "username": " " }""")]
    [InlineData("""{ "password": " " }""")]
    public async Task EditWithInvalidValueIsBadRequestAndChangesNothing(string body)
    {
        var tokens = await _client.Login();
        var request = new HttpRequestMessage(HttpMethod.Patch, "/user")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await TryLogin(WaneApiFactory.LoginUsername, WaneApiFactory.LoginPassword)).StatusCode
        );
        Assert.Equal(HttpStatusCode.OK, (await _client.Refresh(tokens.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task EditWithPasswordOverTheMaximumIsBadRequest()
    {
        var tokens = await _client.Login();

        var response = await Patch(tokens.AccessToken, new { password = new string('a', 129) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
