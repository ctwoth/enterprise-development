using Aspire.Hosting;

public sealed class GeneratorAppHostFixture : IAsyncLifetime
{
    public DistributedApplication App { get; private set; }

    public async Task InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Hotel_AppHost>();
        App = await appHost.BuildAsync();
        await App.StartAsync();
    }

    public async Task DisposeAsync() => await App.DisposeAsync();
}