using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Data.DataAccess;
using EventManager.Models;
using EventManager.Models.DTO;
using Microsoft.EntityFrameworkCore;

namespace EventManager.Application.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _repository;
        public EventService(IEventRepository repository) 
        {
            _repository = repository;
        }

        public async Task<Event?> GetEventAsync(Guid id,CancellationToken cancellationToken)
        {
            return await _repository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<EventInfo?> GetEventInfoAsync(Guid id, CancellationToken cancellationToken)
        {
            var curEvent = await GetEventAsync(id, cancellationToken);
            return curEvent != null ? Map(curEvent) : null; 
        }

        public async Task<PaginatedResult<EventInfo>> GetAllEventsAsync(int page, int pageSize, string? title = null, DateTime? from = null, DateTime? to = null)
        {
            var filtered = _repository.GetAllQuery();

            if (!string.IsNullOrEmpty(title))
            {
                filtered = filtered.Where(ev => ev.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
            }

            if (from != null)
                filtered = filtered.Where(ev => ev.StartAt >= from);

            if(to != null)
                filtered = filtered.Where(ev => ev.EndAt <= to);

            var list = await filtered.ToListAsync();
            int totalCount = list.Count;
            return new PaginatedResult<EventInfo>
            {
                Items = [.. list.Skip((page - 1) * pageSize).Take(pageSize).Select(a => Map(a))],
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }

        public async Task<EventInfo> CreateEventAsync(CreateEvent eventDTO, CancellationToken cancellationToken)
        {
            var createdEvent = Event.Create(
                eventDTO.Title,
                eventDTO.Description,
                eventDTO.StartAt.ToUniversalTime(),
                eventDTO.EndAt.ToUniversalTime(),
                eventDTO.TotalSeats);

            await _repository.AddAsync(createdEvent, cancellationToken);
            return Map(createdEvent);
        }

        private static EventInfo Map(Event curEvent)
        {
            return new EventInfo
            {
                Id = curEvent.Id,
                Title = curEvent.Title,
                Description = curEvent.Description,
                StartAt = curEvent.StartAt,
                EndAt = curEvent.EndAt,
                TotalSeats = curEvent.TotalSeats,
                AvailableSeats = curEvent.AvailableSeats
            };
        }

        public async Task<bool> TryUpdateEventAsync(Guid id, UpdateEvent eventDTO, CancellationToken cancellationToken)
        {
            var existingEvent = await _repository.GetByIdAsync(id, cancellationToken);
            if (existingEvent == null)
                return false;

            existingEvent.Title = eventDTO.Title;
            existingEvent.Description = eventDTO.Description;
            existingEvent.StartAt = eventDTO.StartAt!.Value.ToUniversalTime();
            existingEvent.EndAt = eventDTO.EndAt!.Value.ToUniversalTime();
            
            await _repository.UpdateAsync(existingEvent, cancellationToken);
            return true;
        }

        public async Task UpdateAsync(Event @event, CancellationToken cancellationToken)
        {
            await _repository.UpdateAsync(@event, cancellationToken);
        }

        public async Task<bool> TryDeleteEventAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _repository.RemoveAsync(id,cancellationToken);
        }

        
    }
}
