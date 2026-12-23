using EventManager.Models;
using EventManager.Models.DTO;

namespace EventManager.Application.Services.Interfaces
{
    public interface IEventService
    {
        public Task<EventInfo?> GetEventInfoAsync(Guid id, CancellationToken cancellationToken = default);
        public Task<Event?> GetEventAsync(Guid id, CancellationToken cancellationToken = default);
        public Task<PaginatedResult<EventInfo>> GetAllEventsAsync(int page, int pageSize, string? title = null, DateTime? from = null, DateTime? to = null);
        public Task<EventInfo> CreateEventAsync(CreateEvent eventDTO, CancellationToken cancellationToken = default);
        public Task<bool> TryUpdateEventAsync(Guid id, UpdateEvent eventDTO, CancellationToken cancellationToken = default);
        public Task UpdateAsync(Event @event, CancellationToken cancellationToken = default);
        public Task<bool> TryDeleteEventAsync(Guid id, CancellationToken cancellationToken = default);
        
    }
}
