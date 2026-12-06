using Hotel.Application.Contracts.Booking;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

public class GeneratorIntegrationTests : IClassFixture<GeneratorAppHostFixture>
{
    private readonly GeneratorAppHostFixture _fixture;
    private readonly JsonSerializerOptions _options;

    public GeneratorIntegrationTests(GeneratorAppHostFixture fixture)
    {
        _fixture = fixture;
        _options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };
    }

    [Fact]
    public async Task Generator_ShouldPushDataToApi_AndApiShouldSaveIt()
    {
        await _fixture.App.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        await _fixture.App.ResourceNotifications.WaitForResourceAsync(
            "generator",
            r => r.Snapshot.State == KnownResourceStates.Finished,
            CancellationToken.None
        );

        await Task.Delay(TimeSpan.FromSeconds(5));

        var client = _fixture.App.CreateHttpClient("apiservice");
        var response = await client.GetAsync("/api/bookings");

        response.EnsureSuccessStatusCode();
        var bookings = await response.Content.ReadFromJsonAsync<List<BookingResponseDto>>(_options);

        Assert.True(bookings!.Count >= 25, "Generator don't append enough bookings.");
    }
}