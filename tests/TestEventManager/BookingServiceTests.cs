using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Data.DataAccess;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;
using EventManager.Models.DTO;
using EventManager.Models.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TestEventManager
{
    public class BookingServiceTests : IDisposable
    {
        
        private readonly IEventService _eventService;
        private readonly IBookingService _bookingService;
        private readonly ServiceProvider _serviceProvider;
        private readonly IServiceScope _scope;


        public BookingServiceTests()
        {
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase(dbName));
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddScoped<IEventRepository, DBEventRepository>();
            services.AddScoped<IBookingRepository, DBBookingRepository>();

            _serviceProvider = services.BuildServiceProvider();
            _scope = _serviceProvider.CreateScope();
            _eventService = _scope.ServiceProvider.GetRequiredService<IEventService>();
            _bookingService = _scope.ServiceProvider.GetRequiredService<IBookingService>();
        }
        public void Dispose()
        {
            _serviceProvider.Dispose();
            _scope.Dispose();
        }

        private async Task<Guid> CreateTestEvent(int totalSeats)
        {
            using var scope = _serviceProvider.CreateScope();
            var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
            var eventInfo = await eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Тестовое мероприятие",
                StartAt = new DateTime(2026, 11, 11),
                EndAt = new DateTime(2027, 01, 01),
                TotalSeats = totalSeats
            }, CancellationToken.None);
            return eventInfo.Id;
        }
        /// <summary>
        /// создание брони для существующего события — возвращается BookingInfo со статусом Pending;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "CreateBookingAsync")]
        public async Task CreateBookingAsync_WhenEventFound_ReturnNewBooking()
        {
            var eventId = await CreateTestEvent(100);
            
            var result = await _bookingService.CreateBookingAsync(eventId);

            result.Should().NotBeNull();
            result.Id.Should().NotBe(Guid.Empty);
            result.EventId.Should().Be(eventId);
            result.Status.Should().Be(BookingStatus.Pending);
            (DateTime.UtcNow - result.CreatedAt).TotalSeconds.Should().BeLessThan(1);
            result.Should().BeOfType<Booking>();
        }

        /// <summary>
        /// создание нескольких броней для одного события — все создаются с уникальными Id;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "CreateBookingAsync")]
        public async Task CreateBookingAsync_WhenEventFoundAndCallTwice_ReturnTwoNewBookingForEvent()
        {
            var eventId = await CreateTestEvent(100);
            
            var result1 = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);
            var result2 = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);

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
            var act = async() => await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>().WithMessage($"Событие с id = {eventId} не найдено");
        }

        
        /// <summary>
        /// Создание брони уменьшает AvailableSeats на 1.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_WhenEventExistsAndHasSeats_SuccessAndDegreesSeats()
        {
            int totalSeats = 10;
            var eventId = await CreateTestEvent(totalSeats);
            
            var booking = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);

            booking.Should().NotBeNull();
            booking.EventId.Should().Be(eventId);
            booking.Status.Should().Be(BookingStatus.Pending);

            var @event = await _eventService.GetEventAsync(eventId, CancellationToken.None);
            @event.Should().NotBeNull();
            @event.TotalSeats.Should().Be(totalSeats);
            @event.AvailableSeats.Should().Be(totalSeats - 1);
            
        }

        
        /// <summary>
        /// Создание нескольких броней(до лимита) — все успешны, у каждой уникальный Id.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_MultipleBookings_UpToLimit_SuccessAndUniqueIds()
        {
            int totalSeats = 2;
            var eventId = await CreateTestEvent(totalSeats);

            var booking1 = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);
            var booking2 = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);

            booking1.Should().NotBeNull();
            booking2.Should().NotBeNull();
            booking1.Id.Should().NotBe(booking2.Id);

            var @event = await _eventService.GetEventAsync(eventId, CancellationToken.None);
            @event.Should().NotBeNull();
            @event.AvailableSeats.Should().Be(0);
        }

        /// <summary>
        /// После исчерпания мест следующая попытка выбрасывает NoAvailableSeatsException.
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task CreateBookingAsync_WhenNoAvailableSeats_ThrowsNoAvailableSeatsException()
        {
            int totalSeats = 1;
            var eventId = await CreateTestEvent(totalSeats);

            var booking1 = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);
            var booking2 = async () => await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);
            await booking2.Should().ThrowAsync<NoAvailableSeatsException>()
                .WithMessage("*No available seats*");
        }

        [Fact]
        public async Task Reject_And_ReleaseSeats_RestoresAvailability()
        {
            var eventId = await CreateTestEvent(1);
            
            var booking = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);

            var @event = await _eventService.GetEventAsync(eventId, CancellationToken.None);
            @event.Should().NotBeNull();
            @event.AvailableSeats.Should().Be(0);

            booking.Reject();
            booking.Status.Should().Be(BookingStatus.Rejected);

            @event.ReleaseSeats();
            @event.AvailableSeats.Should().Be(1);

            var booking2 = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);

            @event = await _eventService.GetEventAsync(eventId, CancellationToken.None);
            @event.Should().NotBeNull();
            @event.AvailableSeats.Should().Be(0);
        }

        

        /// <summary>
        /// получение брони по Id — возвращается корректная информация;
        /// </summary>
        /// <returns></returns>
        [Fact]
        [Trait("Category", "GetBookingByIdAsync")]
        public async Task GetBookingByIdAsync_WhenIdExists_ReturnBooking()
        {
            var eventId = await CreateTestEvent(10);

            var booking = await _bookingService.CreateBookingAsync(eventId, CancellationToken.None);
            var result = await _bookingService.GetBookingByIdAsync(booking.Id, CancellationToken.None);

            result.Should().NotBeNull();
            result.Id.Should().Be(booking.Id);
            result.Status.Should().Be(BookingStatus.Pending);
        }
    }
}
