using EventManager.Data.DataAccess;
using EventManager.Models;
using EventManager.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Application
{
    public class BookingProcessor : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<BookingProcessor> logger;

        readonly static TimeSpan processingDelay = TimeSpan.FromSeconds(2);
        readonly static TimeSpan pollingInterval = TimeSpan.FromSeconds(20);

        public BookingProcessor(IServiceScopeFactory scopeFactory, ILogger<BookingProcessor> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected async override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    List<Guid> pendingIds;
                    using (var scope = scopeFactory.CreateScope())
                    {

                        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                        pendingIds = await context.Bookings.Where(b => b.Status == BookingStatus.Pending).Select(b => b.Id).ToListAsync(stoppingToken);
                    }

                    var tasks = pendingIds.Select(bookingId => ProcessBookingAsync(bookingId, stoppingToken));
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

                try
                {
                    await Task.Delay(pollingInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
            }

        }

        private async Task ProcessBookingAsync(Guid bookingId, CancellationToken cancellationToken)
        {
            
            await Task.Delay(processingDelay, cancellationToken);

            try
            {
                using var scope = scopeFactory.CreateScope();

                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var booking = await context.Bookings.FirstOrDefaultAsync(a => a.Id == bookingId, cancellationToken);
                if (booking == null || booking.Status != BookingStatus.Pending)
                    return;

                cancellationToken.ThrowIfCancellationRequested();
                Event? currentEvent = await context.Events.FirstOrDefaultAsync(e => e.Id == booking.EventId, cancellationToken);

                if (currentEvent == null)
                {
                    logger.LogWarning("Бронирование {bookingId} отменено, так как событие {eventId} не найдено",
                        booking.Id, booking.EventId);
                    booking.Reject();
                }
                else
                {
                    booking.Confirm();
                }

                await context.SaveChangesAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Обработка бронирования {bookingId} отменена при остановке сервиса", bookingId);
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка обработки бронирования {bookingId}", bookingId);
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var booking = await context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
                    if (booking != null)
                    {
                        booking.Reject();
                        await context.SaveChangesAsync();
                        var currentEvent = await context.Events.FirstOrDefaultAsync(e => e.Id == booking.EventId, cancellationToken);
                        if (currentEvent != null)
                        {
                            try
                            {
                                if (currentEvent.ReleaseSeats())
                                    await context.SaveChangesAsync(cancellationToken);
                            }
                            catch (Exception releaseEx)
                            {
                                logger.LogError(releaseEx, "Не удалось вернуть места для события {eventId} после ошибки брони {bookingId}", currentEvent.Id, booking.Id);
                            }
                        }
                    }
                }
                catch (Exception rejectEx)
                {
                    logger.LogError(rejectEx, "Не удалось откатить бронирование {bookingId} в Reject", bookingId);
                }
            }
        }
    }
}
