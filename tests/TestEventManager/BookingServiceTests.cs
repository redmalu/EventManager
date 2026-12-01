using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;
using EventManager.Models.DTO;
using EventManager.Models.Enums;
using FluentAssertions;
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

        /// <summary>
        /// создание брони для существующего события — возвращается BookingInfo со статусом Pending;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "CreateBookingAsync")]
        public async Task CreateBookingAsync_WhenEventFound_ReturnNewBooking()
        {
            var eventId = Guid.NewGuid();
            var mockEvent = CreateMockEvent(eventId);
            _mockEventService.Setup( a => a.GetEvent(eventId)).Returns(mockEvent);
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
            var eventId = Guid.NewGuid();
            var mockEvent = CreateMockEvent(eventId);
            _mockEventService.Setup(a => a.GetEvent(eventId)).Returns(mockEvent);
            var bookingService = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var cancellationToken = CancellationToken.None;
            var result1 = await bookingService.CreateBookingAsync(eventId,cancellationToken);
            var result2 = await bookingService.CreateBookingAsync(eventId,cancellationToken);

            result1.Should().NotBeNull();
            result1.Id.Should().NotBe(Guid.Empty);
            result1.EventId.Should().Be(eventId);
            result1.Status.Should().Be(BookingStatus.Pending);
            (DateTime.UtcNow - result1.CreatedAt).TotalSeconds.Should().BeLessThan(1);
            result1.Should().BeOfType<Booking>();

            result2.Should().NotBeNull();
            result2.Id.Should().NotBe(Guid.Empty);
            result2.EventId.Should().Be(eventId);
            result2.Status.Should().Be(BookingStatus.Pending);
            (DateTime.UtcNow - result2.CreatedAt).TotalSeconds.Should().BeLessThan(1);
            result2.Should().BeOfType<Booking>();

            result1.Id.Should().NotBe(result2.Id);

            _mockBookingRepository.Verify(
                x => x.Add(It.Is<Booking>(b => b.EventId == eventId && b.Status == BookingStatus.Pending)),
                Times.Exactly(2));
        }

        private static Event CreateMockEvent(Guid eventId)
        {
            return new Event(100) { Id = eventId, Title = "Мероприятие 1", Description = "Концерт", StartAt = new DateTime(2026, 12, 12), EndAt = new DateTime(2026, 12, 13)};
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
            _mockEventService.Setup(a => a.GetEventInfo(eventId)).Returns((EventInfo?)null);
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
        public async Task CreateBookingAsync_WhenEventExistsAndHasSeats_SuccsesAndDegreesSeats()
        {
            var eventId = Guid.NewGuid();
            var eventEntity = new Event(10) { Id = eventId, Title = "Тестовое мероприятие", StartAt = new DateTime(2026,11,11), EndAt = new DateTime(2027, 01, 01) };
            _mockEventService.Setup(q => q.GetEvent(eventId)).Returns(eventEntity);
            _mockBookingRepository.Setup(q => q.Add(It.IsAny<Booking>())).Returns(true);
            var cancellationToken = CancellationToken.None;
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var booking = await service.CreateBookingAsync(eventId, cancellationToken);

            booking.Should().NotBeNull();
            booking.EventId.Should().Be(eventId);
            booking.Status.Should().Be(BookingStatus.Pending);
            eventEntity.TotalSeats.Should().Be(10);
            eventEntity.AvailableSeats.Should().Be(9);
            _mockBookingRepository.Verify(x => x.Add(It.IsAny<Booking>()), Times.Once);
        }

        /// <summary>
        /// Создание нескольких броней(до лимита) — все успешны, у каждой уникальный Id.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_MultipleBookings_UpToLimit_SuccessAndUniqueIds()
        {
            var eventId = Guid.NewGuid();
            var eventEntity = new Event(2) { Id = eventId };

            _mockEventService.Setup(s => s.GetEvent(eventId)).Returns(eventEntity);
            _mockBookingRepository.Setup(r => r.Add(It.IsAny<Booking>()));
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);

            var booking1 = await service.CreateBookingAsync(eventId, CancellationToken.None);
            var booking2 = await service.CreateBookingAsync(eventId, CancellationToken.None);

            booking1.Should().NotBeNull();
            booking2.Should().NotBeNull();
            booking1.Id.Should().NotBe(booking2.Id);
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
            var eventId = Guid.NewGuid();
            var eventEntity = new Event(1) { Id = eventId }; // Мест нет

            _mockEventService.Setup(s => s.GetEvent(eventId)).Returns(eventEntity);
            var service = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);

            var booking1 = await service.CreateBookingAsync(eventId, CancellationToken.None);
            var booking2 = async () => await service.CreateBookingAsync(eventId, CancellationToken.None);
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
            _mockBookingRepository.Setup(a => a.Get(It.IsAny<Guid>())).Returns(booking);
            var bookingService = new BookingService(_mockBookingRepository.Object, _mockEventService.Object);
            var cancellationToken = CancellationToken.None;
            var result = await bookingService.GetBookingByIdAsync(booking.Id, cancellationToken);

            result.Should().NotBeNull();
            result.Id.Should().Be(booking.Id);
            result.Status.Should().Be(BookingStatus.Pending);
            
        }
    }
}
