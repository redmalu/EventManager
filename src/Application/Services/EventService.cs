using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Models;
using EventManager.Models.DTO;

namespace EventManager.Application.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _repository;
        public EventService(IEventRepository repository) 
        {
            _repository = repository;
        }

        public Event? GetEvent(Guid id)
        {
            return _repository.GetById(id);
        }

        public EventInfo? GetEventInfo(Guid id)
        {
            var curEvent = GetEvent(id);
            return curEvent != null ? Map(curEvent) : null; 
        }

        public PaginatedResult<EventInfo> GetAllEvents(int page, int pageSize, string? title = null, DateTime? from = null, DateTime? to = null)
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

            var list = filtered.ToList();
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

        public EventInfo CreateEvent(CreateEventDTO eventDTO)
        {
            var createdEvent = new Event(eventDTO.TotalSeats)
            {
                Id = Guid.NewGuid(),
                Title = eventDTO.Title,
                Description = eventDTO.Description,
                StartAt = eventDTO.StartAt,
                EndAt = eventDTO.EndAt
            };
            _repository.Add(createdEvent);
            return Map(createdEvent);
        }

        private EventInfo Map(Event curEvent)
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

        public bool TryUpdateEvent(Guid id, UpdateEventDTO eventDTO)
        {
            var existingEvent = _repository.GetById(id);
            if (existingEvent == null)
                return false;

            existingEvent.Title = eventDTO.Title;
            existingEvent.Description = eventDTO.Description;
            existingEvent.StartAt = eventDTO.StartAt;
            existingEvent.EndAt = eventDTO.EndAt;
            _repository.Update(existingEvent);
            return true;
        }

        public void Update(Event @event)
        {
             _repository.Update(@event);
        }

        public bool TryDeleteEvent(Guid id)
        {
            return _repository.Remove(id);
        }
    }
}
