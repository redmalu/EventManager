using EventManager.Data.DataAccess;
using EventManager.Models;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel.DataAnnotations;

namespace TestEventManager
{
    public class EventTests
    {
        public EventTests()
        {
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
        }
        private static Event CreateTestEvent(int totalSeats)
        {
            return Event.Create("Тестовое", null, new DateTime(2026, 12, 12), new DateTime(2026, 12, 13), totalSeats);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Create_WhenTotalSeatsZeroOrLess_ReturnException(int totalSeats)
        {
            var act = () => CreateTestEvent(totalSeats);
            act.Should().Throw<ValidationException>().WithMessage("Общее количество мест на событие должно быть больше 0");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void TryReserveSeats_WhenCountZeroOrLess_ReturnsFalse(int count)
        {
            var totalSeats = 1;
            Event curEvent = CreateTestEvent(totalSeats);

            var result = curEvent.TryReserveSeats(count);

            result.Should().BeFalse();
            curEvent.TotalSeats.Should().Be(totalSeats);
            curEvent.AvailableSeats.Should().Be(totalSeats);
        }

        [Theory]
        [InlineData(2, 1)]
        [InlineData(2, 2)]
        [InlineData(10, 1)]
        public void TryReserveSeats_WhenSeatsAvailable_ReturnsTrueAndDecreasesCount(int totalSeats, int reservedSeats)
        {
            Event curEvent = CreateTestEvent(totalSeats);

            var result = curEvent.TryReserveSeats(reservedSeats);

            result.Should().BeTrue();
            curEvent.TotalSeats.Should().Be(totalSeats);
            curEvent.AvailableSeats.Should().Be(totalSeats - reservedSeats);
        }

        [Fact]
        public void TryReserveSeats_WhenNoSeatsAvailable_ReturnsFalse()
        {
            var totalSeats = 1;
            var count = 2;
            Event curEvent = CreateTestEvent(totalSeats);

            var result = curEvent.TryReserveSeats(count);

            result.Should().BeFalse();
            curEvent.TotalSeats.Should().Be(totalSeats);
            curEvent.AvailableSeats.Should().Be(totalSeats);
        }

        [Fact]
        public void ReleaseSeats_WhenBookingExists_ReturnsTrueAndIncreasesAvailableSeats()
        {
            var totalSeats = 2;
            Event curEvent = CreateTestEvent(totalSeats);
            curEvent.TryReserveSeats(totalSeats);

            var result = curEvent.ReleaseSeats();

            result.Should().BeTrue();
            curEvent.TotalSeats.Should().Be(totalSeats);
            curEvent.AvailableSeats.Should().Be(totalSeats - 1);
        }

        [Fact]
        public void ReleaseSeats_WhenBookingNotFound_ReturnsFalse()
        {
            var totalSeats = 2;
            Event curEvent = CreateTestEvent(totalSeats);
            var available = curEvent.AvailableSeats;
            var result = curEvent.ReleaseSeats();

            result.Should().BeFalse();
            curEvent.AvailableSeats.Should().Be(available);
        }

        
    }
}
