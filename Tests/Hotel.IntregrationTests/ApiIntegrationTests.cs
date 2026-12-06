using System.Net;
using System.Net.Http.Json;
using Hotel.Application.Contracts.Booking;
using Xunit;

public class ApiIntegrationTests : IClassFixture<ApiAppHostFixture>
{
    private readonly ApiAppHostFixture _fixture;
    private readonly HttpClient _client;

    public ApiIntegrationTests(ApiAppHostFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.App.CreateHttpClient("apiservice");
    }

    [Fact]
    public async Task GetBookings_ShouldReturnSeededData()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        var response = await _client.GetAsync("/api/bookings");

        response.EnsureSuccessStatusCode();
        var bookings = await response.Content.ReadFromJsonAsync<List<BookingResponseDto>>();

        Assert.NotNull(bookings);
        Assert.True(bookings.Count == 15, "TestData must have 15 bookings.");
    }

    [Fact]
    public async Task GetAnalytics_ShouldReturnSuccess()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        var response = await _client.GetAsync("/api/analytics/popular-categories");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
    }

    [Fact]
    public async Task FullCrudCycle_ShouldWorkCorrectly()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        var newBooking = new BookingCreateUpdateDto(1, 1, DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 3);
        var createResponse = await _client.PostAsJsonAsync("/api/bookings", newBooking);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.NotNull(createdBooking);
        Assert.True(createdBooking.Id > 0);

        var getResponse = await _client.GetAsync($"/api/bookings/{createdBooking.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updateBooking = new BookingCreateUpdateDto(1, 1, newBooking.CheckInDate, 5);
        var updateResponse = await _client.PutAsJsonAsync($"/api/bookings/{createdBooking.Id}", updateBooking);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var getUpdatedResponse = await _client.GetAsync($"/api/bookings/{createdBooking.Id}");
        var updatedBooking = await getUpdatedResponse.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.Equal(5u, updatedBooking?.DaysOfStay);

        var deleteResponse = await _client.DeleteAsync($"/api/bookings/{createdBooking.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getDeletedResponse = await _client.GetAsync($"/api/bookings/{createdBooking.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedResponse.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_WithInvalidData_ShouldReturnBadRequest()
    {
        await _fixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", CancellationToken.None);

        var invalidBooking = new BookingCreateUpdateDto(1, 1, DateOnly.FromDateTime(DateTime.Today), 0);

        var response = await _client.PostAsJsonAsync("/api/bookings", invalidBooking);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}