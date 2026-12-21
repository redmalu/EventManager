using EventManager.Application.Services;
using EventManager.Data;
using EventManager.Models;
using EventManager.Models.DTO;
using FluentAssertions;
using Moq;

namespace TestEventManager
{
    public class EventServiceTests
    {
        
        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_WhenRepositoryEmpty_ReturnEmptyList()
        {
            int pageSize = 10;
            int page = 1;
            var mockRepository = new Mock<IEventRepository>();

            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(new List<Event>().AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetAllEventsAsync(page, pageSize);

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
            var mockRepository = new Mock<IEventRepository>();
            Dictionary<Guid, Event> list = CreateTestEvents();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(list.Values.AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetAllEventsAsync(page, pageSize);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(2);
            result.Items.First().Title.Should().Be("Мероприятие 1");
            result.TotalPages.Should().Be(1);
            result.Page.Should().Be(page);
        }

        private static Dictionary<Guid, Event> CreateTestEvents()
        {
            var event1 = Event.Create("Мероприятие 1", "Описание 1", new DateTime(2026, 11, 25), new DateTime(2027, 01, 25), 20);
            var event2 = Event.Create("Мероприятие 2", "Описание 2", new DateTime(2026, 10, 15), new DateTime(2026, 12, 15), 30);

            return new Dictionary<Guid, Event>
            {
                [event1.Id] = event1,
                [event2.Id] = event2
            };
        }

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_FilteredByTitle_ReturnsEvents()
        {
            string title = "меро";
            int pageSize = 10;
            int page = 1;
            var mockRepository = new Mock<IEventRepository>();
            Dictionary<Guid, Event> list = Create3MockEvents();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(list.Values.AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetAllEventsAsync(page, pageSize, title: title);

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
            var mockRepository = new Mock<IEventRepository>();
            Dictionary<Guid, Event> list = Create3MockEvents();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(list.Values.AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetAllEventsAsync(page, pageSize, from: from);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(2);
            result.Items.Should().AllSatisfy(e =>
                e.StartAt.Should().BeAfter(from));
        }

        private static Dictionary<Guid, Event> Create3MockEvents()
        {
            var event1 = Event.Create("Мероприятие 1", null, new DateTime(2026, 12, 01), new DateTime(2026, 12, 02), 20);
            var event2 = Event.Create("Мероприятие 2", null, new DateTime(2026, 12, 10), new DateTime(2026, 12, 22), 30);
            var event3 = Event.Create("Конференция IT", null, new DateTime(2027, 12, 01), new DateTime(2027, 12, 02), 50);

            return new Dictionary<Guid, Event>
            {
                [event1.Id] = event1,
                [event2.Id] = event2,
                [event3.Id] = event3
            };
        }

        [Fact]
        [Trait("Category", "GetAll")]
        public async Task GetAllEvents_FilteredByEndAt_ReturnsEvents()
        {
            DateTime to = new(2026, 12, 22);
            int pageSize = 10;
            int page = 1;
            var mockRepository = new Mock<IEventRepository>();
            Dictionary<Guid, Event> list = Create3MockEvents();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(list.Values.AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetAllEventsAsync(page, pageSize, to: to);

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
            var mockRepository = new Mock<IEventRepository>();
            Dictionary<Guid, Event> list = Create3MockEvents();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(list.Values.AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetAllEventsAsync(page, pageSize, from: from, to: to);

            result.Should().NotBeNull();
            result.Items.Should().HaveCount(1);

            var resultEvent = result.Items.First();
            resultEvent.StartAt.Should().BeOnOrAfter(from);
            resultEvent.EndAt.Should().BeOnOrBefore(to);
            resultEvent.Title.ToLower().Should().Contain(title);
        }

        [Fact]
        [Trait("Category", "GetEvent")]
        public async Task GetEvent_WhenIdExist_ReturnEvent()
        {
            Dictionary<Guid, Event> list = CreateTestEvents();
            var expectedId = list.Values.First(a => a.Title == "Мероприятие 1").Id;

            var mockRepository = new Mock<IEventRepository>();
            mockRepository.Setup(repo => repo.GetById(It.IsAny<Guid>())).Returns<Guid>(id => list.TryGetValue(id, out var e) ? e : null);
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetEventInfoAsync(expectedId, CancellationToken.None);

            result.Should().NotBeNull();
            result.Id.Should().Be(expectedId);
            result.Title.Should().Be("Мероприятие 1");
        }

        [Fact]
        [Trait("Category", "GetEvent")]
        public async Task GetEvent_WhenIdNotExist_ReturnNull()
        {
            var expectedId = Guid.NewGuid();
            Dictionary<Guid, Event> list = CreateTestEvents();
            var mockRepository = new Mock<IEventRepository>();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(list.Values.AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.GetEventInfoAsync(expectedId, CancellationToken.None);

            result.Should().BeNull();
        }

        [Fact]
        [Trait("Category", "CreateEvent")]
        public async Task CreateEvent_ReturnEvent()
        {
            string expectedTitle = "Конференция IT";
            CreateEventDTO eventDTO = new()
            {
                Title = expectedTitle,
                Description = "Большая конфа",
                StartAt = new DateTime(2026, 11, 01),
                EndAt = new DateTime(2026, 12, 01),
                TotalSeats = 100
            };

            var mockRepository = new Mock<IEventRepository>();
            mockRepository.Setup(repo => repo.GetAllQuery()).Returns(new List<Event>().AsQueryable());
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.CreateEventAsync(eventDTO, CancellationToken.None);

            result.Should().NotBeNull();
            result.Id.Should().NotBeEmpty(); 
            result.Title.Should().Be(expectedTitle);
        }

        [Fact]
        [Trait("Category", "UpdateEvent")]
        public async Task TryUpdateEvent_WhenIdExists_ReturnTrue()
        {
            Dictionary<Guid, Event> list = CreateTestEvents();
            var targetEvent = list.Values.First(a => a.Title == "Мероприятие 2");
            var targetId = targetEvent.Id;
            var updateEventDTO = new UpdateEventDTO() { Title = "БМК", StartAt = DateTime.Today, EndAt = DateTime.Today.AddMonths(1) };
            
            var repository = MockRepositoryForUpdate(list);
            var eventService = new EventService(repository.Object);
            
            var result = await eventService.TryUpdateEventAsync(targetId, updateEventDTO,CancellationToken.None);
            var resultEvent = await eventService.GetEventInfoAsync(targetId, CancellationToken.None);
            result.Should().BeTrue();
            resultEvent.Should().NotBeNull();
            resultEvent.Title.Should().Be("БМК");
            resultEvent.TotalSeats.Should().Be(30);
            resultEvent.AvailableSeats.Should().Be(30);
            repository.Verify(repo => repo.UpdateAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Once);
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
            var updateEventDTO = new UpdateEventDTO() { Title = "БМК", StartAt = DateTime.Today, EndAt = DateTime.Today.AddMonths(1) };
            Dictionary<Guid, Event> list = CreateTestEvents();

            var repository = MockRepositoryForUpdate(list);
            var eventService = new EventService(repository.Object);

            var result = await eventService.TryUpdateEventAsync(updateId, updateEventDTO,CancellationToken.None);
            result.Should().BeFalse();
        }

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
            Dictionary<Guid, Event> events = CreateTestEvents();
            var targetEvent = events.Values.First(a => a.Title == "Мероприятие 2");
            var targetId = targetEvent.Id;

            var mockRepository = MockRepositoryForDelete(events);
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.TryDeleteEventAsync(targetId, CancellationToken.None);

            var resultEvent = await eventService.GetEventInfoAsync(targetId, CancellationToken.None);
            
            result.Should().BeTrue();
            resultEvent.Should().BeNull();
        }

        [Fact]
        [Trait("Category", "DeleteEvent")]
        public async Task TryDeleteEvent_WhenIdNotExists_ReturnFalse()
        {
            var deletedId = Guid.NewGuid();
            Dictionary<Guid, Event> events = CreateTestEvents();
            Mock<IEventRepository> mockRepository = MockRepositoryForDelete(events);
            var eventService = new EventService(mockRepository.Object);

            var result = await eventService.TryDeleteEventAsync(deletedId, CancellationToken.None);

            result.Should().BeFalse();
        }
        
    }
}