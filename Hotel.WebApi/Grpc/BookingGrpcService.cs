using Grpc.Core;
using Hotel.Application.Contracts.Booking;
using Hotel.Application.Contracts.Protos;

namespace Hotel.WebApi.Grpc;

public class BookingGrpcService : BookingGeneratorService.BookingGeneratorServiceBase
{
    private readonly IBookingService _bookingService;

    public BookingGrpcService(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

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