using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;

namespace EventManager.Application.Services
{
    public class BookingService : IBookingService
    {
        private readonly IBookingRepository _repository;
        private readonly IEventService _eventService;
        private static readonly object _locked = new();
        public BookingService(IBookingRepository repository, IEventService eventService)
        {
            _repository = repository;
            _eventService = eventService;
        }

        public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken)
        {
            lock (_locked)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var @event = _eventService.GetEvent(eventId);
                if (@event == null)
                    throw new ArgumentException($"Событие с id = {eventId} не найдено");

                if (!@event.TryReserveSeats())
                    throw new NoAvailableSeatsException($"No available seats for this event");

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
