using EventManager.Models;

namespace EventManager.Application.Services.Interfaces
{
    public interface IBookingService
    {
        public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default);

        public Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default);
    }
}
