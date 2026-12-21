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
        private static Event CreateEvent(int totalSeats) => Event.Create("Тестовый", "", new DateTime(2026, 12, 01), new DateTime(2026, 12, 12), totalSeats);

        [Fact]
        public async Task CreateBookingAsync_Concurrency_ProtectsFromOverbooking()
        {
            int totalSeats = 5;
            Event eventEntity = CreateEvent(totalSeats); 
            var createdBookings = new ConcurrentBag<Booking>();

            var mockEventService = new Mock<IEventService>();
            mockEventService.Setup(s => s.GetEventAsync(eventEntity.Id,CancellationToken.None)).Returns(Task.FromResult(eventEntity));

            var mockBookingRepository = new Mock<IBookingRepository>();
            mockBookingRepository.Setup(r => r.Add(It.IsAny<Booking>()))
                .Callback<Booking>(b => createdBookings.Add(b));

            var service = new BookingService(mockBookingRepository.Object, mockEventService.Object);

            var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
            {
                try
                {
                    var booking = await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
                    return (Booking: booking, Exception: (Exception?)null);
                }
                catch (Exception ex)
                {
                    return (Booking: (Booking?)null, Exception: ex);
                }
            }));

            var results = await Task.WhenAll(tasks);

            var successful = results.Where(r => r.Exception == null).ToList();
            var failed = results.Where(r => r.Exception is NoAvailableSeatsException).ToList();

            successful.Count.Should().Be(totalSeats, "доступно только 5 мест");
            failed.Count.Should().Be(15, "остальные 15 запросов должны быть отклонены");

            createdBookings.Count.Should().Be(totalSeats, "в репозиторий должно быть сохранено ровно 5 броней");
            eventEntity.AvailableSeats.Should().Be(0, "все места должны быть исчерпаны");
        }

        [Fact]
        public async Task CreateBookingAsync_Concurrency_StressTest()
        {
            int iterations = 300;
            int totalSeats = 5;
            int failedIterations = 0;

            for (int i = 0; i < iterations; i++)
            {
                Event eventEntity = CreateEvent(totalSeats);
                var createdBookings = new ConcurrentBag<Booking>();

                var mockEventService = new Mock<IEventService>();
                mockEventService.Setup(s => s.GetEventAsync(eventEntity.Id, CancellationToken.None)).Returns(Task.FromResult(eventEntity));

                var mockBookingRepository = new Mock<IBookingRepository>();
                mockBookingRepository.Setup(r => r.Add(It.IsAny<Booking>()))
                    .Callback<Booking>(b => createdBookings.Add(b));

                var service = new BookingService(mockBookingRepository.Object, mockEventService.Object);

                var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
                {
                    try
                    {
                        await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
                        return true;
                    }
                    catch (NoAvailableSeatsException)
                    {
                        return false;
                    }
                }));

                var results = await Task.WhenAll(tasks);

                int successfulCount = results.Count(r => r);
                int failedCount = results.Count(r => !r);

                if (successfulCount != totalSeats || failedCount != 15 || createdBookings.Count != totalSeats)
                {
                    failedIterations++;
                }
            }

            failedIterations.Should().Be(0, $"ни одна из {iterations} итераций не должна завершиться с ошибкой");
        }

        [Fact]
        public async Task CreateBookingAsync_Concurrency_GeneratesUniqueIds()
        {
            int totalSeats = 10;
            Event eventEntity = CreateEvent(totalSeats);
            var createdBookings = new ConcurrentBag<Booking>();

            var mockEventService = new Mock<IEventService>();
            mockEventService.Setup(s => s.GetEventAsync(eventEntity.Id, CancellationToken.None)).Returns(Task.FromResult(eventEntity));

            var mockBookingRepository = new Mock<IBookingRepository>();
            mockBookingRepository.Setup(r => r.Add(It.IsAny<Booking>()))
                .Callback<Booking>(b => createdBookings.Add(b));

            var service = new BookingService(mockBookingRepository.Object, mockEventService.Object);

            var tasks = Enumerable.Range(0, 10).Select( _ => Task.Run(async () => 
            {
                try
                {
                    return await service.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
                }
                catch
                {
                    return null; 
                }
            }
            ));

            var results = (await Task.WhenAll(tasks)).Where(b => b != null).ToList();

            results.Count.Should().Be(totalSeats, "все 10 броней должны быть созданы успешно");

            var ids = results.Select(b => b!.Id).ToList();
            ids.Should().OnlyHaveUniqueItems("каждая бронь должна иметь уникальный Id");

            createdBookings.Count.Should().Be(totalSeats);
        }
    }
}
