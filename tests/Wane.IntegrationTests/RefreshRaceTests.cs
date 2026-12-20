namespace Wane.IntegrationTests;

using System.Net;

/// <summary>
/// Two refreshes with the same token at the same moment. The concurrency token of the refresh tokens
/// must let only one of them succeed, so a device never ends with two valid tokens.
/// </summary>
[Collection(IntegrationCollection.Name)]
public class RefreshRaceTests(WaneApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetDatabase();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task OnlyOneOfTwoSimultaneousRefreshesSucceeds()
    {
        // The race is timing dependent, so it is tried several times. Every round must hold the rule.
        for (int round = 0; round < 10; round++)
        {
            var tokens = await _client.Login();

            var responses = await Task.WhenAll(
                Task.Run(() => _client.Refresh(tokens.RefreshToken)),
                Task.Run(() => _client.Refresh(tokens.RefreshToken))
            );

            var statuses = responses.Select(r => r.StatusCode).ToList();
            Assert.True(statuses.Count(s => s == HttpStatusCode.OK) <= 1, $"Round {round}: {string.Join(", ", statuses)}");
            Assert.All(statuses, s => Assert.True(s is HttpStatusCode.OK or HttpStatusCode.Unauthorized, $"Round {round}: {s}"));
            Assert.Contains(HttpStatusCode.Unauthorized, statuses);
        }
    }
}
