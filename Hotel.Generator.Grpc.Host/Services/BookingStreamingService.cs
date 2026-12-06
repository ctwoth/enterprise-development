using Grpc.Net.Client;
using Hotel.Application.Contracts.Protos;
using Hotel.Generator.Grpc.Host.Options;
using Microsoft.Extensions.Options;
using Hotel.Generator;

namespace Hotel.Generator.Grpc.Host.Services;

public class BookingStreamingService : BackgroundService
{
    private readonly BookingGenerator _generator;
    private readonly ILogger<BookingStreamingService> _logger;
    private readonly BookingStreamingOptions _options;

    public BookingStreamingService(
        Hotel.Generator.BookingGenerator generator,
        ILogger<BookingStreamingService> logger,
        IOptions<BookingStreamingOptions> options)
    {
        _generator = generator;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Генератор запущен. Ждем 5 секунд...");
        await Task.Delay(5000, stoppingToken);

        var apiUrl = Environment.GetEnvironmentVariable("services__apiservice__http__0")
                     ?? "http://localhost:5000";

        using var channel = GrpcChannel.ForAddress(apiUrl);

        var client = new BookingGeneratorService.BookingGeneratorServiceClient(channel);

        var clientIds = Enumerable.Range(1, 10);
        var roomIds = Enumerable.Range(1, 10);

        _logger.LogInformation("Генерирую {Count} броней...", _options.BookingCount);

        var generatedBookings = _generator.Generate(clientIds, roomIds, _options.BookingCount);

        _logger.LogInformation("Начинаю стриминговую отправку...");

        using var call = client.GenerateBookings(cancellationToken: stoppingToken);

        try
        {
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
                _logger.LogInformation("Отправлена бронь для ClientId: {ClientId}", request.ClientId);

                await Task.Delay(_options.DelayMilliseconds, stoppingToken);
            }

            await call.RequestStream.CompleteAsync();
            var response = await call.ResponseAsync;

            _logger.LogInformation("Сервер ответил: {Message}. Создано записей: {CreatedCount}",
                response.Message, response.CreatedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при стриминге");
        }
    }
}