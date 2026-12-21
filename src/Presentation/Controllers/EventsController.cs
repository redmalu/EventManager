using EventManager.Application.Services.Interfaces;
using EventManager.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.Presentation.Controllers
{
    [ApiController]
    [Route("api/events")]
    
    public class EventsController : ControllerBase
    {
        private readonly IEventService _eventService;
        private readonly ILogger<EventsController> _logger;

        private ObjectResult GetProblem400(string message) => Problem(
                                detail: message,
                                statusCode: StatusCodes.Status400BadRequest,
                                title: "Некорректная валидация входных данных");
        private ObjectResult GetProblem404(Guid id) => Problem(
                                detail: $"Событие с ID = {id} не найдено",
                                statusCode: StatusCodes.Status404NotFound,
                                title: "Событие не найдено");

        public EventsController(IEventService eventService, ILogger<EventsController> logger)
        {
            _eventService = eventService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<PaginatedResult<EventInfo>>> GetAll(string? title, DateTime? from, DateTime? to, int page = 1, int pageSize = 10)
        {
            if (page < 1)
                return GetProblem400("Номер страницы не должен быть меньше 1");
            else if ((pageSize < 5 || pageSize > 100))
                return GetProblem400("Размер страницы не должен быть меньше 5 и больше 100");

            return Ok( await _eventService.GetAllEventsAsync(page, pageSize, title, from, to));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<EventInfo>> Get(Guid id, CancellationToken cancellationToken)
        {
            var _event = await _eventService.GetEventInfoAsync(id, cancellationToken);
            return _event == null ? GetProblem404(id) : Ok(_event);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public async Task<IActionResult> Post(CreateEventDTO eventDTO, CancellationToken cancellationToken) 
        {
            var currentEvent = await _eventService.CreateEventAsync(eventDTO, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = currentEvent.Id }, currentEvent);
        }
        
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(Guid id, UpdateEventDTO eventDTO, CancellationToken cancellationToken) 
        {
            var result = await _eventService.TryUpdateEventAsync(id, eventDTO, cancellationToken);
            return result ? NoContent() : GetProblem404(id);
        }

        
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) 
        {
            var result = await _eventService.TryDeleteEventAsync(id, cancellationToken);
            return result ? NoContent() : GetProblem404(id);
        }
    }
}
