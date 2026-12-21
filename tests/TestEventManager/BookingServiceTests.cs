using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;
using EventManager.Models.DTO;
using EventManager.Models.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace TestEventManager
{
    public class BookingServiceTests
    {
        private readonly Mock<IBookingRepository> _mockBookingRepository;
        private readonly Mock<IEventService> _mockEventService;

        public BookingServiceTests()
        {
            _mockBookingRepository = new Mock<IBookingRepository>();
            _mockEventService = new Mock<IEventService>();

        }

        private static Event CreateTestEvent(int totalSeats) => Event.Create("Тестовое мероприятие", null, new DateTime(2026, 11, 11), new DateTime(2027, 01, 01), totalSeats);

        /// <summary>
        /// создание брони для существующего события — возвращается BookingInfo со статусом Pending;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "CreateBookingAsync")]
        public async Task CreateBookingAsync_WhenEventFound_ReturnNewBooking()
        {
            var eventId = Guid.NewGuid();
            var mockEvent = CreateTestEvent(100);
            _mockEventService.Setup( a => a.GetEventAsync(eventId, It.IsAny<CancellationToken>())).ReturnsAsync(mockEvent);
            var bookingService = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var cancellationToken = CancellationToken.None;
            var result = await bookingService.CreateBookingAsync(eventId,cancellationToken);

            result.Should().NotBeNull();
            result.Id.Should().NotBe(Guid.Empty);
            result.EventId.Should().Be(eventId);
            result.Status.Should().Be(BookingStatus.Pending);
            (DateTime.UtcNow - result.CreatedAt).TotalSeconds.Should().BeLessThan(1);
            result.Should().BeOfType<Booking>();

            _mockBookingRepository.Verify(
                x => x.Add(It.Is<Booking>(b => b.EventId == eventId && b.Status == BookingStatus.Pending)),
                Times.Once);
        }

        /// <summary>
        /// создание нескольких броней для одного события — все создаются с уникальными Id;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "CreateBookingAsync")]
        public async Task CreateBookingAsync_WhenEventFoundAndCallTwice_ReturnTwoNewBookingForEvent()
        {
            var mockEvent = CreateTestEvent(100);
            _mockEventService.Setup(a => a.GetEventAsync(mockEvent.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mockEvent);
            var bookingService = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var cancellationToken = CancellationToken.None;
            var result1 = await bookingService.CreateBookingAsync(mockEvent.Id, cancellationToken);
            var result2 = await bookingService.CreateBookingAsync(mockEvent.Id, cancellationToken);

            result1.Should().NotBeNull();
            result1.Id.Should().NotBe(Guid.Empty);
            result1.EventId.Should().Be(mockEvent.Id);
            result1.Status.Should().Be(BookingStatus.Pending);
            (DateTime.UtcNow - result1.CreatedAt).TotalSeconds.Should().BeLessThan(1);
            result1.Should().BeOfType<Booking>();

            result2.Should().NotBeNull();
            result2.Id.Should().NotBe(Guid.Empty);
            result2.EventId.Should().Be(mockEvent.Id);
            result2.Status.Should().Be(BookingStatus.Pending);
            (DateTime.UtcNow - result2.CreatedAt).TotalSeconds.Should().BeLessThan(1);
            result2.Should().BeOfType<Booking>();

            result1.Id.Should().NotBe(result2.Id);

            _mockBookingRepository.Verify(
                x => x.Add(It.Is<Booking>(b => b.EventId == mockEvent.Id && b.Status == BookingStatus.Pending)),
                Times.Exactly(2));
        }

        /// <summary>
        /// создание брони для несуществующего события;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "CreateBookingAsync")]
        public async Task CreateBookingAsync_WhenEventNotFound_ReturnException()
        {
            var eventId = Guid.NewGuid();
            _mockEventService.Setup(a => a.GetEventInfoAsync(eventId, It.IsAny<CancellationToken>())).ReturnsAsync((EventInfo?)null);
            var bookingService = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var cancellationToken = CancellationToken.None;
            
            var act = async() => await bookingService.CreateBookingAsync(eventId, cancellationToken);

            await act.Should().ThrowAsync<NotFoundException>().WithMessage($"Событие с id = {eventId} не найдено");
            _mockBookingRepository.Verify(x => x.Add(It.IsAny<Booking>()), Times.Never);
        }

        
        /// <summary>
        /// Создание брони уменьшает AvailableSeats на 1.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_WhenEventExistsAndHasSeats_SuccessAndDegreesSeats()
        {
            int totalSeats = 10;
            var eventEntity = CreateTestEvent(totalSeats);
            _mockEventService.Setup(q => q.GetEventAsync(eventEntity.Id, It.IsAny<CancellationToken>())).ReturnsAsync(eventEntity);
            _mockBookingRepository.Setup(q => q.AddAsync(It.IsAny<Booking>())).ReturnsAsync(true);
            var cancellationToken = CancellationToken.None;
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var booking = await service.CreateBookingAsync(eventEntity.Id, cancellationToken);

            booking.Should().NotBeNull();
            booking.EventId.Should().Be(eventEntity.Id);
            booking.Status.Should().Be(BookingStatus.Pending);
            eventEntity.TotalSeats.Should().Be(totalSeats);
            eventEntity.AvailableSeats.Should().Be(totalSeats - 1);
            _mockBookingRepository.Verify(x => x.Add(It.IsAny<Booking>()), Times.Once);
        }

        
        /// <summary>
        /// Создание нескольких броней(до лимита) — все успешны, у каждой уникальный Id.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_MultipleBookings_UpToLimit_SuccessAndUniqueIds()
        {
            int totalSeats = 2;
            var eventEntity = CreateTestEvent(totalSeats);

            _mockEventService.Setup(s => s.GetEventAsync(eventEntity.Id, It.IsAny<CancellationToken>())).ReturnsAsync(eventEntity);
            _mockBookingRepository.Setup(r => r.AddAsync(It.IsAny<Booking>()));
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);

            var booking1 = await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
            var booking2 = await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);

            booking1.Should().NotBeNull();
            booking2.Should().NotBeNull();
            booking1.Id.Should().NotBe(booking2.Id);
            eventEntity.AvailableSeats.Should().Be(0);
        }

        [Fact]
        public async Task Reject_And_ReleaseSeats_RestoresAvailability()
        {
            var eventEntity = CreateTestEvent(1);
            
            _mockEventService.Setup(s => s.GetEventAsync(eventEntity.Id, It.IsAny<CancellationToken>())).ReturnsAsync(eventEntity);
            _mockBookingRepository.Setup(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()));
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);

            var booking = await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);

            eventEntity.AvailableSeats.Should().Be(0);

            booking.Reject();
            booking.Status.Should().Be(BookingStatus.Rejected);

            eventEntity.ReleaseSeats();
            eventEntity.AvailableSeats.Should().Be(1);

            var booking2 = await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);

            eventEntity.AvailableSeats.Should().Be(0);
        }

        /// <summary>
        /// После исчерпания мест следующая попытка выбрасывает NoAvailableSeatsException.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_WhenNoAvailableSeats_ThrowsNoAvailableSeatsException()
        {
            // Arrange
            int totalSeats = 1;
            var eventEntity = CreateTestEvent(totalSeats);

            _mockEventService.Setup(s => s.GetEventAsync(eventEntity.Id, It.IsAny<CancellationToken>())).ReturnsAsync(eventEntity);
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);

            var booking1 = await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
            var booking2 = async () => await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
            await booking2.Should().ThrowAsync<NoAvailableSeatsException>()
                .WithMessage("*No available seats*");

            _mockBookingRepository.Verify(r => r.Add(It.IsAny<Booking>()), Times.Once);
        }

        /// <summary>
        /// получение брони по Id — возвращается корректная информация;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "GetBookingByIdAsync")]
        public async Task GetBookingByIdAsync_WhenIdExists_ReturnBooking()
        {
            var eventId = Guid.NewGuid();
            var booking = Booking.CreatePending(eventId); 
            _mockBookingRepository.Setup(a => a.GetAsync(It.IsAny<Guid>())).ReturnsAsync(booking);
            var bookingService = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var cancellationToken = CancellationToken.None;
            var result = await bookingService.GetBookingByIdAsync(booking.Id, cancellationToken);

            result.Should().NotBeNull();
            result.Id.Should().Be(booking.Id);
            result.Status.Should().Be(BookingStatus.Pending);
            
        }
    }
}
