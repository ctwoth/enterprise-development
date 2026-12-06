using Hotel.Application.Contracts.Booking;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

public class ApiIntegrationTests : IClassFixture<ApiAppHostFixture>
{
    private readonly ApiAppHostFixture _fixture;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _options;

    public ApiIntegrationTests(ApiAppHostFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.App.CreateHttpClient("apiservice");
        _options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };
    }

    [Fact]
    public async Task GetBookings_ShouldReturnSeededData()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        var response = await _client.GetAsync("/api/bookings", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var bookings = await response.Content
            .ReadFromJsonAsync<List<BookingResponseDto>>(_options, TestContext.Current.CancellationToken);

        Assert.NotNull(bookings);
        Assert.True(bookings.Count >= 15, "TestData must have at least 15 bookings.");
    }

    [Fact]
    public async Task GetAnalytics_ShouldReturnSuccess()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", TestContext.Current.CancellationToken);

        var response = await _client.GetAsync(
            "/api/analytics/top5-rooms", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.NotNull(result);
    }

    [Fact]
    public async Task FullCrudCycle_ShouldWorkCorrectly()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", TestContext.Current.CancellationToken);

        var newBooking = new BookingCreateUpdateDto(1, 1, DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 3);
        var createResponse = await _client.
            PostAsJsonAsync("/api/bookings", newBooking, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdBooking = await createResponse.Content.
            ReadFromJsonAsync<BookingResponseDto>(_options, TestContext.Current.CancellationToken);
        Assert.NotNull(createdBooking);
        Assert.True(createdBooking.Id > 0);

        var getResponse = await _client.GetAsync(
            $"/api/bookings/{createdBooking.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updateBooking = new BookingCreateUpdateDto(1, 1, newBooking.CheckInDate, 5);
        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/bookings/{createdBooking.Id}", updateBooking, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var getUpdatedResponse = await _client.GetAsync(
            $"/api/bookings/{createdBooking.Id}", TestContext.Current.CancellationToken);
        var updatedBooking = await getUpdatedResponse.Content
            .ReadFromJsonAsync<BookingResponseDto>(_options, TestContext.Current.CancellationToken);
        Assert.Equal(5u, updatedBooking?.DaysOfStay);

        var deleteResponse = await _client.DeleteAsync(
            $"/api/bookings/{createdBooking.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getDeletedResponse = await _client.GetAsync(
            $"/api/bookings/{createdBooking.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, getDeletedResponse.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_WithInvalidData_ShouldReturnBadRequest()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        var invalidBooking = new BookingCreateUpdateDto(1, 1, DateOnly.FromDateTime(DateTime.Today), 0);

        var response = await _client.PostAsJsonAsync(
            "/api/bookings", invalidBooking, TestContext.Current.CancellationToken );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}