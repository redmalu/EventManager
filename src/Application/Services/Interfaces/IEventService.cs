using EventManager.Models;
using EventManager.Models.DTO;

namespace EventManager.Application.Services.Interfaces
{
    public interface IEventService
    {
        public Task<EventInfo?> GetEventInfoAsync(Guid id);
        public Task<Event?> GetEventAsync(Guid id);
        public Task<PaginatedResult<EventInfo>> GetAllEventsAsync(int page, int pageSize, string? title, DateTime? from, DateTime? to);
        public Task<EventInfo> CreateEventAsync(CreateEventDTO eventDTO);
        public Task<bool> TryUpdateEventAsync(Guid id, UpdateEventDTO eventDTO);
        public Task UpdateAsync(Event @event);
        public Task<bool> TryDeleteEventAsync(Guid id);
        
    }
}
