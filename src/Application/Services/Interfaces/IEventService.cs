using EventManager.Models;
using EventManager.Models.DTO;

namespace EventManager.Application.Services.Interfaces
{
    public interface IEventService
    {
        public Task<EventInfo?> GetEventInfoAsync(Guid id, CancellationToken cancellationToken);
        public Task<Event?> GetEventAsync(Guid id, CancellationToken cancellationToken);
        public Task<PaginatedResult<EventInfo>> GetAllEventsAsync(int page, int pageSize, string? title, DateTime? from, DateTime? to);
        public Task<EventInfo> CreateEventAsync(CreateEventDTO eventDTO, CancellationToken cancellationToken);
        public Task<bool> TryUpdateEventAsync(Guid id, UpdateEventDTO eventDTO, CancellationToken cancellationToken);
        public Task UpdateAsync(Event @event, CancellationToken cancellationToken);
        public Task<bool> TryDeleteEventAsync(Guid id, CancellationToken cancellationToken);
        
    }
}
