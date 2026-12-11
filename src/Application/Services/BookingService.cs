using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;

namespace EventManager.Application.Services
{
    public class BookingService(IBookingRepository repository, IEventService eventService) : IBookingService
    {
        private readonly IBookingRepository _repository = repository;
        private readonly IEventService _eventService = eventService;
        private static readonly object _locked = new();

        public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken)
        {
            lock (_locked)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var @event = _eventService.GetEvent(eventId) ?? throw new NotFoundException($"Событие с id = {eventId} не найдено");
                if (!@event.TryReserveSeats())
                    throw new NoAvailableSeatsException($"No available seats for this event");

                _eventService.Update(@event);

                var booking = Booking.CreatePending(eventId);
                _repository.Add(booking);

                return Task.FromResult(booking);
            }
        }

        public Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_repository.Get(bookingId));
        }
    }
}
