using Grpc.Net.Client;
using Hotel.Application.Contracts.Protos;
using Hotel.Generator.Grpc.Host.Options;
using Microsoft.Extensions.Options;

namespace Hotel.Generator.Grpc.Host.Services;

/// <summary>
/// Сервис генерации и отправки броней в поток
/// </summary>
public class BookingStreamingService : BackgroundService
{
    private readonly BookingGenerator _generator;
    private readonly ILogger<BookingStreamingService> _logger;
    private readonly BookingStreamingOptions _options;
    private readonly IHostApplicationLifetime _hostApplicationLifetime;

    public BookingStreamingService(
        BookingGenerator generator,
        ILogger<BookingStreamingService> logger,
        IOptions<BookingStreamingOptions> options,
        IHostApplicationLifetime hostApplicationLifetime
        )
    {
        _generator = generator;
        _logger = logger;
        _options = options.Value;
        _hostApplicationLifetime = hostApplicationLifetime;
    }

    /// <summary>
    /// Генерация броней и отправка в обработчик
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Generator started. Waiting for 5 seconds...");
        await Task.Delay(5000, stoppingToken);

        try
        {
            var apiUrl = Environment.GetEnvironmentVariable("services__apiservice__https__0")
                         ?? "https://localhost:5000";

            using var channel = GrpcChannel.ForAddress(apiUrl);
            var client = new BookingGeneratorService.BookingGeneratorServiceClient(channel);

            var clientIds = Enumerable.Range(1, 10);
            var roomIds = Enumerable.Range(1, 10);

            _logger.LogInformation("Generate {Count} bookings...", _options.BookingCount);

            var generatedBookings = _generator.Generate(clientIds, roomIds, _options.BookingCount);

            _logger.LogInformation("Starting streaming sending...");

            using var call = client.GenerateBookings(cancellationToken: stoppingToken);

            foreach (var bookingDto in generatedBookings)
            {
                var request = new CreateBookingGrpcRequest
                {
                    ClientId = bookingDto.ClientId ?? 0,
                    RoomId = bookingDto.RoomId ?? 0,
                    CheckInDate = bookingDto.CheckInDate?.ToString("yyyy-MM-dd") ?? "",
                    DaysOfStay = bookingDto.DaysOfStay ?? 0
                };

                await call.RequestStream.WriteAsync(request);
                _logger.LogInformation("Sending booking for ClientId: {ClientId}", request.ClientId);

                await Task.Delay(_options.DelayMilliseconds, stoppingToken);
            }

            await call.RequestStream.CompleteAsync();
            var response = await call.ResponseAsync;

            _logger.LogInformation("Server responce: {Message}. records made: {CreatedCount}",
                response.Message, response.CreatedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while streaming");
        }
        finally
        {
            _logger.LogInformation("Done. Stoping work...");
            _hostApplicationLifetime.StopApplication();
        }
    }
}