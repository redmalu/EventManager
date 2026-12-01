using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;
using FluentAssertions;
using Moq;
using System.Collections.Concurrent;

namespace TestEventManager
{
    public class BookingServiceConcurrencyTests
    {
        [Fact]
        public async Task CreateBookingAsync_Concurrency_ProtectsFromOverbooking()
        {
            var eventId = Guid.NewGuid();
            
            var eventEntity = new Event(5) { Id = eventId };
            var createdBookings = new ConcurrentBag<Booking>();

            var mockEventService = new Mock<IEventService>();
            mockEventService.Setup(s => s.GetEvent(eventId)).Returns(eventEntity);

            var mockBookingRepository = new Mock<IBookingRepository>();
            mockBookingRepository.Setup(r => r.Add(It.IsAny<Booking>()))
                .Callback<Booking>(b => createdBookings.Add(b));

            var service = new BookingService(mockBookingRepository.Object, mockEventService.Object);

            var tasks = Enumerable.Range(0, 20).Select(async _ =>
            {
                try
                {
                    var booking = await service.CreateBookingAsync(eventId, CancellationToken.None);
                    return new { Booking = booking, Exception = (Exception?)null };
                }
                catch (Exception ex)
                {
                    return new { Booking = (Booking?)null, Exception = ex };
                }
            });

            var results = await Task.WhenAll(tasks);

            var successful = results.Where(r => r.Exception == null).ToList();
            var failed = results.Where(r => r.Exception is NoAvailableSeatsException).ToList();

            successful.Count.Should().Be(5, "доступно только 5 мест");
            failed.Count.Should().Be(15, "остальные 15 запросов должны быть отклонены");

            createdBookings.Count.Should().Be(5, "в репозиторий должно быть сохранено ровно 5 броней");
            eventEntity.AvailableSeats.Should().Be(0, "все места должны быть исчерпаны");
        }

        [Fact]
        public async Task CreateBookingAsync_Concurrency_GeneratesUniqueIds()
        {
            var eventId = Guid.NewGuid();
            var eventEntity = new Event(10) { Id = eventId };
            var createdBookings = new ConcurrentBag<Booking>();

            var mockEventService = new Mock<IEventService>();
            mockEventService.Setup(s => s.GetEvent(eventId)).Returns(eventEntity);

            var mockBookingRepository = new Mock<IBookingRepository>();
            mockBookingRepository.Setup(r => r.Add(It.IsAny<Booking>()))
                .Callback<Booking>(b => createdBookings.Add(b));

            var service = new BookingService(mockBookingRepository.Object, mockEventService.Object);

            var tasks = Enumerable.Range(0, 10).Select(async _ =>
            {
                try
                {
                    return await service.CreateBookingAsync(eventId, CancellationToken.None);
                }
                catch
                {
                    return null; 
                }
            });

            var results = (await Task.WhenAll(tasks)).Where(b => b != null).ToList();

            results.Count.Should().Be(10, "все 10 броней должны быть созданы успешно");

            var ids = results.Select(b => b!.Id).ToList();
            ids.Should().OnlyHaveUniqueItems("каждая бронь должна иметь уникальный Id");

            createdBookings.Count.Should().Be(10);
        }
    }
}
