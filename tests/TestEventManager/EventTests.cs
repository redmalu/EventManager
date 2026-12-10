using EventManager.Models;
using FluentAssertions;

namespace TestEventManager
{
    public class EventTests
    {
        private static Event CreateTestEvent(int totalSeats)
        {
            return Event.Create("Тестовое", null, new DateTime(2026, 12, 12), new DateTime(2026, 12, 13), totalSeats);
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

        //      ReleaseSeats_WhenBookingExists_ReturnsTrue — базовый позитивный
        //      ReleaseSeats_WhenSuccess_IncreasesAvailableSeats — проверка состояния
        //      ReleaseSeats_WhenBookingNotFound_ReturnsFalse — базовый негативный
        //      ReleaseSeats_WhenBookingAlreadyReleased_ReturnsFalse — защита от двойного возврата
        //      ReleaseSeats_DoesNotExceedTotalCapacity — защита от переполнения
        //      ReleaseSeats_ConcurrentCalls_DoesNotDoubleRelease — конкурентность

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
