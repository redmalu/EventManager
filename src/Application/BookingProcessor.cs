using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Models;

namespace EventManager.Application
{
    public class BookingProcessor : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<BookingProcessor> logger;

        private readonly SemaphoreSlim semaphoreSlim = new SemaphoreSlim(1, 1);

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
                    var bookingRepository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
                    var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
                    var pendingBooking = bookingRepository.GetPending();
                    var tasks = pendingBooking.Select(booking => ProccessBookingAsync(booking, stoppingToken, bookingRepository, eventService));
                    await Task.WhenAll(tasks);
                }
                await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
            }

        }

        private async Task ProccessBookingAsync(Booking booking, CancellationToken stoppingToken, IBookingRepository bookingRepository, IEventService eventService)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            Event? currentEvent = null;

            await semaphoreSlim.WaitAsync(stoppingToken);
            try
            {
                stoppingToken.ThrowIfCancellationRequested();
                currentEvent = eventService.GetEvent(booking.EventId);
                if (currentEvent == null)
                {
                    booking.Reject();
                    bookingRepository.Update(booking);
                    logger.LogWarning($"Бронирование {booking.Id} отменено, так как событие {booking.EventId} не найдено");
                }
                else
                {
                    booking.Confirm();
                    bookingRepository.Update(booking);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation($"Бронирование {booking.Id} отменено пользователем");
                throw;
            }
            catch (Exception ex)
            {
                booking.Reject();
                bookingRepository.Update(booking);
                if (currentEvent != null)
                {
                    if (currentEvent.ReleaseSeats())
                        eventService.Update(currentEvent);
                }
                logger.LogError(ex, $"Ошибка обработки бронирования {booking.Id}");
            }
            finally
            {
                semaphoreSlim.Release();
            }
        }
    }
}
