using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;
using Microsoft.VisualBasic;

namespace EventManager.Application.Services
{
    public class BookingService(IBookingRepository repository, IEventService eventService) : IBookingService
    {
        private readonly IBookingRepository _repository = repository;
        private readonly IEventService _eventService = eventService;
        //private static readonly object _locked = new();
        private static SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);

        public async Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken)
        {
            semaphore.Wait();
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var @event = await _eventService.GetEventAsync(eventId) ?? throw new NotFoundException($"Событие с id = {eventId} не найдено");
                if (!@event.TryReserveSeats())
                    throw new NoAvailableSeatsException($"No available seats for this event");

                await _eventService.UpdateAsync(@event);

                var booking = Booking.CreatePending(eventId);
                _repository.Add(booking);

                return booking;
            }
            finally 
            { 
                semaphore.Release(); 
            }
        }

        public Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_repository.Get(bookingId));
        }
    }
}
