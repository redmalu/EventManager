using EventManager.Data.DataAccess;
using EventManager.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;

namespace EventManager.Data
{
    //public class MemoryEventRepository : IEventRepository
    //{
    //    private static ConcurrentDictionary<Guid,Event> _events = new ConcurrentDictionary<Guid, Event>();
    //    public IQueryable<Event> GetAllQuery() => _events.Values.AsQueryable();
    //    public Event? GetById(Guid id) => _events.TryGetValue(id, out var e) ? e : null;
    //    public void Add(Event e) => _events.TryAdd(e.Id, e);
    //    public void Update(Event e) => _events[e.Id] = e;
    //    public bool Remove(Guid id) => _events.Remove(id, out Event? @event);

    //}

    public class DBEventRepository : IEventRepository
    {
        private AppDbContext _context;
        public DBEventRepository(AppDbContext dbContext) { _context = dbContext; }

        public IQueryable<Event> GetAllQuery() => _context.Events.AsQueryable();
        public Event? GetById(Guid id) => _context.Events.FirstOrDefault(a => a.Id == id);

        public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _context.Events.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        }
        public void Add(Event e)
        {
            _context.Events.Add(e);
            _context.SaveChanges();
        }

        public async Task AddAsync(Event e, CancellationToken cancellationToken)
        {
            await _context.Events.AddAsync(e, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public void Update(Event e)
        {
            _context.Events.Update(e);
            _context.SaveChanges();
        }

        public async Task UpdateAsync(Event e, CancellationToken cancellationToken)
        {
            //_context.Events.Update(e);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public bool Remove(Guid id)
        {
            var existEvent = _context.Events.FirstOrDefault(a => a.Id == id);
            if (existEvent == null)
                return false;

            _context.Remove(existEvent);
            _context.SaveChanges();
            return true;
        }
        
        public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken)
        {
            var existEvent = await _context.Events.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (existEvent == null)
                return false;

            _context.Remove(existEvent);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    public interface IEventRepository
    {
        IQueryable<Event> GetAllQuery();
        Event? GetById(Guid id);
        Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        void Add(Event e);
        Task AddAsync(Event e, CancellationToken cancellationToken);
        void Update(Event e);
        Task UpdateAsync(Event e, CancellationToken cancellationToken);
        bool Remove(Guid id);
        Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken);
    }
}
