using Aspire.Hosting;
using Aspire.Hosting.Testing;

namespace FunEvents.Tests;

public class ApiFixture : IAsyncLifetime
{
    private DistributedApplication? app;
    public HttpClient Http { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.FunEvents_AppHost>();
        app = await builder.BuildAsync();
        await app.StartAsync();
        await app.ResourceNotifications.WaitForResourceHealthyAsync("api")
            .WaitAsync(TimeSpan.FromMinutes(2));
        Http = app.CreateHttpClient("api", "http");
    }

    public async Task DisposeAsync()
    {
        if (app is not null) await app.DisposeAsync();
    }
}