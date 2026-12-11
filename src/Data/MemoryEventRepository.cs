using EventManager.Models;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;

namespace EventManager.Data
{
    public class MemoryEventRepository : IEventRepository
    {
        private static ConcurrentDictionary<Guid,Event> _events = new ConcurrentDictionary<Guid, Event>();
        public IQueryable<Event> GetAllQuery() => _events.Values.AsQueryable();
        public Event? GetById(Guid id) => _events.TryGetValue(id, out var e) ? e : null;
        public void Add(Event e) => _events.TryAdd(e.Id, e);
        public void Update(Event e) => _events[e.Id] = e;
        public bool Remove(Guid id) => _events.Remove(id, out Event? @event);

    }

    public interface IEventRepository
    {
        IQueryable<Event> GetAllQuery();
        public Event? GetById(Guid id);
        void Add(Event e);
        void Update(Event e);
        bool Remove(Guid id);
    }
}
