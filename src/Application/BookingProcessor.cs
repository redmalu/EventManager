using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Models;
using EventManager.Models.Enums;

namespace EventManager.Application
{
    public class BookingProcessor : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<BookingProcessor> logger;

        private readonly SemaphoreSlim semaphoreSlim = new(1, 1);

        public BookingProcessor(IServiceScopeFactory scopeFactory, ILogger<BookingProcessor> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected async override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using (var scope = scopeFactory.CreateScope())
                {
                    try
                    {
                        var bookingRepository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
                        var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
                        var pendingBooking = bookingRepository.GetPending();
                        var tasks = pendingBooking.Select(booking => ProcessBookingAsync(booking.Id, stoppingToken, bookingRepository, eventService));
                        await Task.WhenAll(tasks);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Ошибка при обработке очереди бронирования");
                    }
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
            }

        }

        private async Task ProcessBookingAsync(Guid id, CancellationToken stoppingToken, IBookingRepository bookingRepository, IEventService eventService)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            await semaphoreSlim.WaitAsync(stoppingToken);
            try
            {
                var booking = bookingRepository.Get(id);
                if (booking == null || booking.Status != BookingStatus.Pending)
                    return;

                Event? currentEvent = null;
                try
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    currentEvent = await eventService.GetEventAsync(booking.EventId);
                    if (currentEvent == null)
                    {
                        logger.LogWarning("Бронирование {bookingId} отменено, так как событие {eventId} не найдено", booking.Id, booking.EventId);
                        booking.Reject();
                    }
                    else
                    {
                        booking.Confirm();
                    }

                    bookingRepository.Update(booking);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    logger.LogInformation("Обработка бронирования {bookingId} отменена при остановке сервиса", booking.Id);
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Ошибка обработки бронирования {bookingId}", booking.Id);

                    try
                    {
                        booking.Reject();
                        bookingRepository.Update(booking);
                    }
                    catch (Exception rejectEx)
                    {
                        logger.LogError(rejectEx, "Не удалось откатить бронирование {bookingId} в Reject", booking.Id);
                    }
                    if (currentEvent != null)
                    {
                        try
                        {
                            if (currentEvent.ReleaseSeats())
                                await eventService.UpdateAsync(currentEvent);
                        }
                        catch (Exception releaseEx)
                        {
                            logger.LogError(releaseEx, "Не удалось вернуть места для события {eventId} после ошибки брони {bookingId}", currentEvent.Id, booking.Id);
                        }
                    }
                }
            }
            finally
            {
                semaphoreSlim.Release();
            }
        }
    }
}
