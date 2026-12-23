using EventManager.Application.Services;
using EventManager.Application.Services.Interfaces;
using EventManager.Data;
using EventManager.Data.DataAccess;
using EventManager.Infrastructure.Middlewares;
using EventManager.Models;
using EventManager.Models.DTO;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TestEventManager
{
    public class BookingServiceConcurrencyTests : IDisposable
    {
        private readonly ServiceProvider _serviceProvider;

        public BookingServiceConcurrencyTests()
        {
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase(dbName));
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddScoped<IEventRepository, DBEventRepository>();
            services.AddScoped<IBookingRepository, DBBookingRepository>();

            _serviceProvider = services.BuildServiceProvider();
        }

        public void Dispose()
        {
            _serviceProvider.Dispose();
        }

        private async Task<Guid> CreateEvent(int totalSeats)
        {
            using var scope = _serviceProvider.CreateScope();
            var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
            var eventInfo = await eventService.CreateEventAsync(new CreateEvent
            {
                Title = "Тестовый",
                StartAt = new DateTime(2026, 12, 01),
                EndAt = new DateTime(2026, 12, 12),
                TotalSeats = totalSeats
            }, CancellationToken.None);
            return eventInfo.Id;
        }


        //[Fact]
        //public async Task CreateBookingAsync_Concurrency_ProtectsFromOverbooking()
        //{
        //    int totalSeats = 5;
        //    var eventEntity = await CreateEvent(totalSeats); 
        //    var createdBookings = new ConcurrentBag<Booking>();

        //    var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
        //    {
        //        try
        //        {
        //            var booking = await _bookingService.CreateBookingAsync(eventEntity.Id, CancellationToken.None);
        //            return (Booking: booking, Exception: (Exception?)null);
        //        }
        //        catch (Exception ex)
        //        {
        //            return (Booking: (Booking?)null, Exception: ex);
        //        }
        //    }));

        //    var results = await Task.WhenAll(tasks);

        //    var successful = results.Where(r => r.Exception == null).ToList();
        //    var failed = results.Where(r => r.Exception is NoAvailableSeatsException).ToList();

        //    successful.Count.Should().Be(totalSeats, "доступно только 5 мест");
        //    failed.Count.Should().Be(15, "остальные 15 запросов должны быть отклонены");

        //    createdBookings.Count.Should().Be(totalSeats, "в репозиторий должно быть сохранено ровно 5 броней");
        //    eventEntity.AvailableSeats.Should().Be(0, "все места должны быть исчерпаны");
        //}

        [Fact]
        public async Task CreateBookingAsync_Concurrency_ProtectsFromOverbooking()
        {
            int totalSeats = 5;
            var eventId = await CreateEvent(totalSeats);
            
            const int requestCount = 20;
            var tasks = Enumerable.Range(0, requestCount).Select(_ => Task.Run(async () =>
            {
                using var scope = _serviceProvider.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                try
                {
                    var booking = await bookingService.CreateBookingAsync(eventId, CancellationToken.None);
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

            using (var scope = _serviceProvider.CreateScope())
            {
                var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
                var @event = await eventService.GetEventAsync(eventId, CancellationToken.None);
                @event.Should().NotBeNull();
                @event.AvailableSeats.Should().Be(0, "все места должны быть исчерпаны");
            }
        }

        [Fact]
        public async Task CreateBookingAsync_Concurrency_StressTest()
        {
            int iterations = 300;
            int totalSeats = 5;
            int failedIterations = 0;

            for (int i = 0; i < iterations; i++)
            {
                var eventId = await CreateEvent(totalSeats);
                
                var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
                {
                    using var scope = _serviceProvider.CreateScope();
                    var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                    try
                    {
                        await bookingService.CreateBookingAsync(eventId, CancellationToken.None);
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

                if (successfulCount != totalSeats || failedCount != 15)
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
            var eventId = await CreateEvent(totalSeats);
            
            var tasks = Enumerable.Range(0, 10).Select( _ => Task.Run(async () => 
            {
                using var scope = _serviceProvider.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                try
                {
                    return await bookingService.CreateBookingAsync(eventId, CancellationToken.None);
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
        }
    }
}
