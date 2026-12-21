using EventManager.Data.DataAccess;
using EventManager.Models;
using EventManager.Models.Enums;
using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Data
{
    //public class MemoryBookingRepository : IBookingRepository
    //{
    //    private static ConcurrentDictionary<Guid, Booking> _dictionary = new();

    //    public Booking? Get(Guid id) => _dictionary.TryGetValue(id, out var booking) ? booking : null;

    //    public List<Booking> GetAll() => [.. _dictionary.Values];

    //    public List<Booking> GetPending()
    //    {
    //        return [.. _dictionary.Values.Where(a => a.Status == BookingStatus.Pending)];
    //    }
    //    public List<Booking> GetByEventId(Guid eventId) =>
    //        [.. _dictionary.Values.Where(a => a.EventId == eventId).OrderBy(a => a.CreatedAt)];


    //    public bool Add(Booking booking)
    //    {
    //        ArgumentNullException.ThrowIfNull(booking);
    //        return _dictionary.TryAdd(booking.Id, booking);
    //    }
        

    //    public bool Delete(Booking booking)
    //    {
    //        ArgumentNullException.ThrowIfNull(booking);
    //        return _dictionary.TryRemove(booking.Id, out _);
    //    }

    //    public bool Update(Booking booking)
    //    {
    //        ArgumentNullException.ThrowIfNull(booking);

    //        return _dictionary.TryGetValue(booking.Id, out var existing)
    //            && _dictionary.TryUpdate(booking.Id, booking, existing);
    //    }
    //}

    public class DBBookingRepository : IBookingRepository
    {
        private readonly AppDbContext _context;

        public DBBookingRepository(AppDbContext context)
        {
            _context = context;
        }

        public Booking? Get(Guid id) =>
            _context.Bookings.FirstOrDefault(b => b.Id == id);

        public List<Booking> GetAll() =>
            _context.Bookings.ToList();

        public List<Booking> GetPending() =>
            _context.Bookings
                .Where(b => b.Status == BookingStatus.Pending)
                .ToList();

        public List<Booking> GetByEventId(Guid eventId) =>
            _context.Bookings
                .Where(b => b.EventId == eventId)
                .OrderBy(b => b.CreatedAt)
                .ToList();

        public bool Add(Booking booking)
        {
            ArgumentNullException.ThrowIfNull(booking);
            _context.Bookings.Add(booking);
            return _context.SaveChanges() > 0;
        }

        public bool Update(Booking booking)
        {
            ArgumentNullException.ThrowIfNull(booking);
            _context.Bookings.Update(booking);
            return _context.SaveChanges() > 0;
        }

        public bool Delete(Booking booking)
        {
            ArgumentNullException.ThrowIfNull(booking);
            _context.Bookings.Remove(booking);
            return _context.SaveChanges() > 0;
        }

        public async Task<Booking?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            await _context.Bookings.FirstOrDefaultAsync( b => b.Id == id);

        public async Task<List<Booking>> GetAllAsync(CancellationToken cancellationToken = default) =>
            await _context.Bookings.ToListAsync(cancellationToken);

        public async Task<List<Booking>> GetPendingAsync(CancellationToken cancellationToken = default) =>
            await _context.Bookings
                .Where(b => b.Status == BookingStatus.Pending)
                .ToListAsync(cancellationToken);

        public async Task<List<Booking>> GetByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default) =>
            await _context.Bookings
                .Where(b => b.EventId == eventId)
                .OrderBy(b => b.CreatedAt)
                .ToListAsync(cancellationToken);

        public async Task<bool> AddAsync(Booking booking, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(booking);
            await _context.Bookings.AddAsync(booking, cancellationToken);
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        public async Task<bool> UpdateAsync(Booking booking, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(booking);
            _context.Bookings.Update(booking);
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        public async Task<bool> DeleteAsync(Booking booking, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(booking);
            _context.Bookings.Remove(booking);
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

    }

    public interface IBookingRepository
    {
        Booking? Get(Guid id);
        List<Booking> GetAll();
        List<Booking> GetPending();
        List<Booking> GetByEventId(Guid eventId);
        bool Add(Booking booking);
        bool Update(Booking booking);
        bool Delete(Booking booking);

        // Асинхронные методы
        Task<Booking?> GetAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<Booking>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<List<Booking>> GetPendingAsync(CancellationToken cancellationToken = default);
        Task<List<Booking>> GetByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default);
        Task<bool> AddAsync(Booking booking, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(Booking booking, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Booking booking, CancellationToken cancellationToken = default);
    }
}
