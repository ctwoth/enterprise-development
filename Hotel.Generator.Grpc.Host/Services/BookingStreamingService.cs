using Grpc.Net.Client;
using Hotel.Application.Contracts.Protos;
using Hotel.Generator.Grpc.Host.Options;
using Microsoft.Extensions.Options;

namespace Hotel.Generator.Grpc.Host.Services;

/// <summary>
/// Сервис генерации и отправки броней в поток
/// </summary>
/// <param name="generator">Bogus-генератор</param>
/// <param name="logger">Логгер потока</param>
/// <param name="options">Параметры генератора</param>
/// <param name="hostApplicationLifetime">Управление состоянием сервиса</param>
public class BookingStreamingService(
        BookingGenerator generator,
        ILogger<BookingStreamingService> logger,
        IOptions<BookingStreamingOptions> options,
        IHostApplicationLifetime hostApplicationLifetime
        ) : BackgroundService
{
    /// <summary>
    /// Генерация броней и отправка в обработчик
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Generator started. Waiting for 5 seconds...");
        await Task.Delay(5000, stoppingToken);

        var apiUrl = Environment.GetEnvironmentVariable("services__apiservice__https__0")
                     ?? "https://localhost:5000";

        using var channel = GrpcChannel.ForAddress(apiUrl);
        var client = new BookingGeneratorService.BookingGeneratorServiceClient(channel);

        var clientIds = Enumerable.Range(1, 10);
        var roomIds = Enumerable.Range(1, 10);

        logger.LogInformation("Generate {Count} bookings...", options.Value.BookingCount);

        var generatedBookings = generator.Generate(clientIds, roomIds, options.Value.BookingCount);

        logger.LogInformation("Starting streaming sending...");

        using var call = client.GenerateBookings(cancellationToken: stoppingToken);

        foreach (var bookingDto in generatedBookings)
        {
            try
            {
                var request = new CreateBookingGrpcRequest
                {
                    ClientId = bookingDto.ClientId ?? 0,
                    RoomId = bookingDto.RoomId ?? 0,
                    CheckInDate = bookingDto.CheckInDate?.ToString("yyyy-MM-dd") ?? "",
                    DaysOfStay = bookingDto.DaysOfStay ?? 0
                };

                await call.RequestStream.WriteAsync(request);
                logger.LogInformation("Sending booking for ClientId: {ClientId}", request.ClientId);

                await Task.Delay(options.Value.DelayMilliseconds, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while streaming");
            }
        }

        await call.RequestStream.CompleteAsync();
        var response = await call.ResponseAsync;

        logger.LogInformation("Server responce: {Message}. records made: {CreatedCount}",
            response.Message, response.CreatedCount);

        logger.LogInformation("Done. Stoping work...");
        hostApplicationLifetime.StopApplication();
    }
}