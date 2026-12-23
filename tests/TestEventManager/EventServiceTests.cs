using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Data.DataAccess;
using EventManager.Models;
using EventManager.Models.DTO;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace TestEventManager
{
    public class EventServiceTests
    {
        private readonly IEventService _eventService;
        public EventServiceTests()
        {
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<IEventRepository, DBEventRepository>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
            _eventService = services.BuildServiceProvider().GetRequiredService<IEventService>();
        }

        private Task Create2TestEvents()
        {
            var task1 = _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 1",
                Description = "Описание 1",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 02),
                TotalSeats = 20
            }, CancellationToken.None);

            var task2 = _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 2",
                Description = "Описание 2",
                StartAt = new DateTime(2026, 12, 10),
                EndAt = new DateTime(2026, 12, 22),
                TotalSeats = 30
            }, CancellationToken.None);

            return Task.WhenAll(task1, task2);
        }

        #region GetAllEvents
        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_WhenRepositoryEmpty_ReturnEmptyList()
        {
            int pageSize = 10;
            int page = 1;
            
            var result = await _eventService.GetAllEventsAsync(page, pageSize);

            result.Should().NotBeNull();
            result.Items.Should().BeEmpty();
            result.TotalCount.Should().Be(0);
            result.PageSize.Should().Be(pageSize);
            result.TotalPages.Should().Be(0);
        }

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_ReturnsAllData()
        {
            int pageSize = 10;
            int page = 1;
            
            await Create2TestEvents();
            
            var result = await _eventService.GetAllEventsAsync(page, pageSize);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(2);
            result.Items.First().Title.Should().Be("Мероприятие 1");
            result.TotalPages.Should().Be(1);
            result.Page.Should().Be(page);
        }

        private Task Create3MockEvents()
        {
            var task1 = _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 1",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 02),
                TotalSeats = 20
            }, CancellationToken.None);

            var task2 = _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 2",
                StartAt = new DateTime(2026, 12, 10),
                EndAt = new DateTime(2026, 12, 22),
                TotalSeats = 30
            }, CancellationToken.None);

            var task3 = _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Конференция IT",
                StartAt = new DateTime(2027, 12, 01),
                EndAt = new DateTime(2027, 12, 02),
                TotalSeats = 50
            }, CancellationToken.None);

            return Task.WhenAll(task1, task2, task3);
        }

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_FilteredByTitle_ReturnsEvents()
        {
            string title = "меро";
            int pageSize = 10;
            int page = 1;
            await Create3MockEvents();

            var result = await _eventService.GetAllEventsAsync(page, pageSize, title: title);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(2);
            result.Items.Should().AllSatisfy(e =>
                e.Title.ToLower().Should().Contain(title));
        }

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_FilteredByStartAt_ReturnsEvents()
        {
            DateTime from = new(2026, 12, 02);
            int pageSize = 10;
            int page = 1;
            await Create3MockEvents();
            
            var result = await _eventService.GetAllEventsAsync(page, pageSize, from: from);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(2);
            result.Items.Should().AllSatisfy(e =>
                e.StartAt.Should().BeAfter(from));
        }

        

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_FilteredByEndAt_ReturnsEvents()
        {
            DateTime to = new(2026, 12, 22);
            int pageSize = 10;
            int page = 1;
            await Create3MockEvents();
            
            var result = await _eventService.GetAllEventsAsync(page, pageSize, to: to);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(2);
            result.Items.Should().AllSatisfy(e =>
                e.EndAt.Should().BeOnOrBefore(to));
        }

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_FilteredByStartAt_EndAt_Title_ReturnsEvents()
        {
            string title = "меро";
            DateTime from = new(2026, 12, 02);
            DateTime to = new(2026, 12, 22);
            int pageSize = 10;
            int page = 1;
            await Create3MockEvents();
            
            var result = await _eventService.GetAllEventsAsync(page, pageSize, from: from, to: to);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(1);

            var resultEvent = result.Items.First();
            resultEvent.StartAt.Should().BeOnOrAfter(from);
            resultEvent.EndAt.Should().BeOnOrBefore(to);
            resultEvent.Title.ToLower().Should().Contain(title);
        }
        #endregion

        #region GetEvent
        [Fact]
        [Trait("Category", "GetEvent")]
        public async Task GetEvent_WhenIdExist_ReturnEvent()
        {
            var expectedEvent = await _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 1",
                Description = "Описание 1",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 02),
                TotalSeats = 20
            }, CancellationToken.None);

            var result = await _eventService.GetEventInfoAsync(expectedEvent.Id, CancellationToken.None);

            result.Should().NotBeNull();
            result.Id.Should().Be(expectedEvent.Id);
            result.Title.Should().Be("Мероприятие 1");
        }

        [Fact]
        [Trait("Category", "GetEvent")]
        public async Task GetEvent_WhenIdNotExist_ReturnNull()
        {
            var expectedId = Guid.NewGuid();
            var @event = await _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 1",
                Description = "Описание 1",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 02),
                TotalSeats = 20
            }, CancellationToken.None);

            var result = await _eventService.GetEventInfoAsync(expectedId, CancellationToken.None);
            result.Should().BeNull();
        }
        #endregion

        #region CreateEvent
        [Fact]
        [Trait("Category", "CreateEvent")]
        public async Task CreateEvent_ReturnEvent()
        {
            string expectedTitle = "Конференция IT";
            CreateEvent eventDTO = new()
            {
                Title = expectedTitle,
                Description = "Большая конфа",
                StartAt = new DateTime(2026, 11, 01),
                EndAt = new DateTime(2026, 12, 01),
                TotalSeats = 100
            };

            var result = await _eventService.CreateEventAsync(eventDTO, CancellationToken.None);

            result.Should().NotBeNull();
            result.Id.Should().NotBeEmpty(); 
            result.Title.Should().Be(expectedTitle);
        }
        #endregion

        #region UpdateEvent
        [Fact]
        [Trait("Category", "UpdateEvent")]
        public async Task TryUpdateEvent_WhenIdExists_ReturnTrue()
        {
            var targetEvent = await _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 1",
                Description = "Описание 1",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 02),
                TotalSeats = 30
            }, CancellationToken.None);

            var targetId = targetEvent.Id;
            var updateEventDTO = new UpdateEvent() { Title = "БМК", StartAt = DateTime.Today, EndAt = DateTime.Today.AddMonths(1) };
            
            //var repository = MockRepositoryForUpdate(list);
            //var eventService = new EventService(repository.Object);
            
            var result = await _eventService.TryUpdateEventAsync(targetId, updateEventDTO, CancellationToken.None);
            var resultEvent = await _eventService.GetEventInfoAsync(targetId, CancellationToken.None);
            result.Should().BeTrue();
            resultEvent.Should().NotBeNull();
            resultEvent.Title.Should().Be("БМК");
            resultEvent.TotalSeats.Should().Be(30);
            resultEvent.AvailableSeats.Should().Be(30);
        }

        private static Mock<IEventRepository> MockRepositoryForUpdate(Dictionary<Guid, Event> list)
        {
            var mockRepository = new Mock<IEventRepository>();
            mockRepository.Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns<Guid, CancellationToken>((id, _) => Task.FromResult(list.TryGetValue(id, out var e) ? e : null)); 
            mockRepository.Setup(repo => repo.UpdateAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()));
            return mockRepository;
        }

        [Fact]
        [Trait("Category", "UpdateEvent")]
        public async Task TryUpdateEvent_WhenIdNotExists_ReturnFalse()
        {
            var updateId = Guid.NewGuid();
            var updateEventDTO = new UpdateEvent() { Title = "БМК", StartAt = DateTime.Today, EndAt = DateTime.Today.AddMonths(1) };
            await Create2TestEvents();

            //var repository = MockRepositoryForUpdate(list);
            //var eventService = new EventService(repository.Object);

            var result = await _eventService.TryUpdateEventAsync(updateId, updateEventDTO,CancellationToken.None);
            result.Should().BeFalse();
        }
        #endregion

        #region DeleteEvent

        private static Mock<IEventRepository> MockRepositoryForDelete(Dictionary<Guid, Event> events)
        {
            var mockRepository = new Mock<IEventRepository>();
            mockRepository.Setup(repo => repo.GetById(It.IsAny<Guid>())).Returns<Guid>(id => events.TryGetValue(id, out var e) ? e : null);
            mockRepository.Setup(repo => repo.Remove(It.IsAny<Guid>())).Returns<Guid>(id => events.Remove(id));
            return mockRepository;
        }

        [Fact]
        [Trait("Category", "DeleteEvent")]
        public async Task TryDeleteEvent_WhenIdExists_ReturnTrue()
        {
            var targetEvent = await _eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Мероприятие 1",
                Description = "Описание 1",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 02),
                TotalSeats = 20
            }, CancellationToken.None);

            var targetId = targetEvent.Id;

            var result = await _eventService.TryDeleteEventAsync(targetId, CancellationToken.None);

            var resultEvent = await _eventService.GetEventInfoAsync(targetId, CancellationToken.None);
            
            result.Should().BeTrue();
            resultEvent.Should().BeNull();
        }

        [Fact]
        [Trait("Category", "DeleteEvent")]
        public async Task TryDeleteEvent_WhenIdNotExists_ReturnFalse()
        {
            var deletedId = Guid.NewGuid();
            await Create2TestEvents();
            
            var result = await _eventService.TryDeleteEventAsync(deletedId, CancellationToken.None);

            result.Should().BeFalse();
        }
        #endregion
    }
}