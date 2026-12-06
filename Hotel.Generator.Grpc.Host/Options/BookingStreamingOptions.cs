namespace Hotel.Generator.Grpc.Host.Options;

/// <summary>
/// Настройки потоковой генерации бронирований
/// </summary>
public class BookingStreamingOptions
{
    /// <summary>
    /// Количество броней для отправки
    /// </summary>
    public int BookingCount { get; set; } = 50;

    /// <summary>
    /// Задержка между отправками
    /// </summary>
    public int DelayMilliseconds { get; set; } = 100;
}