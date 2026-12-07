using Grpc.Core;
using Hotel.Application.Contracts.Booking;
using Hotel.Application.Contracts.Protos;

namespace Hotel.WebApi.Grpc;

/// <summary>
/// gRPC-сервис приема сгенерированных бронирований
/// </summary>
public class BookingGrpcService : BookingGeneratorService.BookingGeneratorServiceBase
{
    private readonly IBookingService _bookingService;

    /// <summary>
    /// Конструктор
    /// </summary>
    /// <param name="bookingService">Сервис бронированний</param>
    public BookingGrpcService(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>
    /// Чтение броней из потока и отпрвка их в ДБ
    /// </summary>
    /// <param name="requestStream">Поток броней</param>
    /// <param name="context">Контекст вызова gRPC</param>
    /// <returns>Кол-во обработанных записей</returns>
    public override async Task<BookingGenerationSummary> GenerateBookings(
        IAsyncStreamReader<CreateBookingGrpcRequest> requestStream,
        ServerCallContext context)
    {
        var count = 0;

        await foreach (var request in requestStream.ReadAllAsync(context.CancellationToken))
        {
            var dto = new BookingCreateUpdateDto(
                request.ClientId,
                request.RoomId,
                DateOnly.Parse(request.CheckInDate),
                request.DaysOfStay
            );

            await _bookingService.CreateAsync(dto, context.CancellationToken);
            count++;
        }

        return new BookingGenerationSummary
        {
            CreatedCount = count,
            Message = "Все брони успешно обработаны и сохранены"
        };
    }
}