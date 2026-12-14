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
        private readonly AppDbContext _context;
        public EventService(IEventRepository repository, AppDbContext dbContext) 
        {
            _repository = repository;
            _context = dbContext;
        }

        public async Task<Event?> GetEventAsync(Guid id)
        {
            //return _repository.GetById(id);
            return await _context.Events.FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<EventInfo?> GetEventInfoAsync(Guid id)
        {
            var curEvent = await GetEventAsync(id);
            return curEvent != null ? Map(curEvent) : null; 
        }

        public async Task<PaginatedResult<EventInfo>> GetAllEventsAsync(int page, int pageSize, string? title = null, DateTime? from = null, DateTime? to = null)
        {
            //var filtered = _repository.GetAllQuery();

            var filtered = _context.Events.AsQueryable();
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

        public async Task<EventInfo> CreateEventAsync(CreateEventDTO eventDTO)
        {
            var createdEvent = Event.Create(
                eventDTO.Title,
                eventDTO.Description,
                eventDTO.StartAt,
                eventDTO.EndAt,
                eventDTO.TotalSeats);

            //_repository.Add(createdEvent);
            await _context.Events.AddAsync(createdEvent);
            await _context.SaveChangesAsync();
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

        public async Task<bool> TryUpdateEventAsync(Guid id, UpdateEventDTO eventDTO)
        {
            //var existingEvent = _repository.GetById(id);
            var existingEvent = await _context.Events.FirstOrDefaultAsync(a => a.Id == id);
            if (existingEvent == null)
                return false;

            existingEvent.Title = eventDTO.Title;
            existingEvent.Description = eventDTO.Description;
            existingEvent.StartAt = eventDTO.StartAt;
            existingEvent.EndAt = eventDTO.EndAt;
            //_repository.Update(existingEvent);
            _context.Events.Update(existingEvent);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task UpdateAsync(Event @event)
        {
            // _repository.Update(@event);
            _context.Update(@event);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> TryDeleteEventAsync(Guid id)
        {
            //   return _repository.Remove(id);
            var e = _context.Events.FirstOrDefault(a => a.Id == id);
            if (e == null)
                return false;

            _context.Remove(e);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
