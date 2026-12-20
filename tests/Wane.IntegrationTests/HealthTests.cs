namespace Wane.IntegrationTests;

using System.Net;

/// <summary>Checks that the application starts against the container, before any real test exists.</summary>
[Collection(IntegrationCollection.Name)]
public class HealthTests(WaneApiFactory factory) : IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabase();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task HealthIsOpen()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/auth/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
