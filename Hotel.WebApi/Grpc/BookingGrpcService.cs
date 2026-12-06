using Grpc.Core;
using Hotel.Application.Contracts.Booking;
using Hotel.Application.Contracts.Protos;

namespace Hotel.WebApi.Grpc;

/// <summary>
/// Сервис генерации броней
/// </summary>
public class BookingGrpcService : BookingGeneratorService.BookingGeneratorServiceBase
{
    private readonly IBookingService _bookingService;
    /// <summary>
    /// 
    /// </summary>
    /// <param name="bookingService"></param>
    public BookingGrpcService(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="requestStream">Поток запросов</param>
    /// <param name="context">Контекст сервера</param>
    /// <returns></returns>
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
            Message = "Все брони успешно обработаны"
        };
    }
}