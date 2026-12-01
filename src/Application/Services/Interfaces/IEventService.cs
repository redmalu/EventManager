using EventManager.Models;
using EventManager.Models.DTO;

namespace EventManager.Application.Services.Interfaces
{
    public interface IEventService
    {
        public EventInfo? GetEventInfo(Guid id);
        public Event? GetEvent(Guid id);
        public PaginatedResult<EventInfo> GetAllEvents(int page, int pageSize, string? title, DateTime? from, DateTime? to);
        public EventInfo CreateEvent(CreateEventDTO eventDTO);
        public bool TryUpdateEvent(Guid id, UpdateEventDTO eventDTO);
        public void Update(Event @event);
        public bool TryDeleteEvent(Guid id);
        
    }
}
