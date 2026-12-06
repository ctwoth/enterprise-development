using Aspire.Hosting;

/// <summary>
/// Фикстура AppHost для тестов, с поздним запуском генератора
/// </summary>
public sealed class ApiAppHostFixture : IAsyncLifetime
{
    public DistributedApplication App { get; private set; }

    public async Task InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Hotel_AppHost>(
            new[] { "App:StartGenerator=false" }
        );

        App = await appHost.BuildAsync();
        await App.StartAsync();
    }

    public async Task DisposeAsync() => await App.DisposeAsync();
}