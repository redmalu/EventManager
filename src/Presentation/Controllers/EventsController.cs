using EventManager.Application.Services.Interfaces;
using EventManager.Models;
using EventManager.Models.DTO;
using Microsoft.AspNetCore.Mvc;

namespace EventManager.Presentation.Controllers
{
    [ApiController]
    [Route("api/events")]
    
    public class EventsController : ControllerBase
    {
        private readonly IEventService _eventService;
        private readonly IBookingService _bookingService;
        private readonly ILogger<EventsController> _logger;

        private ObjectResult GetProblem400(string message) => Problem(
                                detail: message,
                                statusCode: StatusCodes.Status400BadRequest,
                                title: "Некорректная валидация входных данных");
        private ObjectResult GetProblem404(Guid id) => Problem(
                                detail: $"Событие с ID = {id} не найдено",
                                statusCode: StatusCodes.Status404NotFound,
                                title: "Событие не найдено");

        public EventsController(IEventService eventService, IBookingService bookingService, ILogger<EventsController> logger)
        {
            _eventService = eventService;
            _bookingService = bookingService;
            _logger = logger;
        }

        [HttpGet]
        public ActionResult<PaginatedResult<EventInfo>> GetAll(string? title, DateTime? from, DateTime? to, int page = 1, int pageSize = 10)
        {
            if (page < 1)
                return GetProblem400("Номер страницы не должен быть меньше 1");
            else if ((pageSize < 5 || pageSize > 100))
                return GetProblem400("Размер страницы не должен быть меньше 5 и больше 100");

            return Ok(_eventService.GetAllEvents(page, pageSize, title, from, to));
        }

        [HttpGet("{id}")]
        public ActionResult<EventInfo> Get(Guid id)
        {
            var _event = _eventService.GetEventInfo(id);
            return _event == null ? GetProblem404(id) : Ok(_event);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]

        public IActionResult Post(CreateEventDTO eventDTO) 
        {
            var currentEvent = _eventService.CreateEvent(eventDTO);
            return CreatedAtAction(nameof(Get), new { id = currentEvent.Id }, currentEvent);
        }
        
        [HttpPut("{id}")]
        public IActionResult Put(Guid id, UpdateEventDTO eventDTO) 
        {
            var result = _eventService.TryUpdateEvent(id, eventDTO);
            return result ? NoContent() : GetProblem404(id);
        }

        
        [HttpDelete("{id}")]
        public IActionResult Delete(Guid id) 
        {
            var result = _eventService.TryDeleteEvent(id);
            return result ? NoContent() : GetProblem404(id);
        }
    }
}
