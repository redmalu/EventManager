using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Xunit.Sdk;

namespace EventManager.Models
{
    public class Event
    {
        public required Guid Id { get; set; }
        public required string Title { get; set; }
        public string? Description { get; set; }
        public required DateTime StartAt { get; set; }
        public required DateTime EndAt { get; set; }
        public int TotalSeats { get; private set; }
        public int AvailableSeats { get; private set; }
        public int ReservedSeats => TotalSeats - AvailableSeats;

        private Event(int totalSeats)
        {
            TotalSeats = totalSeats;
            AvailableSeats = totalSeats;
        }

        public static Event Create(string title, string? description, DateTime startAt, DateTime endAt, int? totalSeats)
        {
            if (totalSeats == null || totalSeats <= 0)
                throw new ValidationException("Общее количество мест на событие должно быть больше 0");

            return new Event(totalSeats.Value)
            { 
                Id = Guid.NewGuid(), Title = title, Description = description, StartAt = startAt, EndAt = endAt 
            };
        }

        public bool TryReserveSeats(int count = 1)
        {
            if (count <= 0)
                return false;

            if (AvailableSeats < count)
                return false;
            AvailableSeats -= count;
            return true;
        }

        public bool ReleaseSeats(int count = 1)
        {
            if (count <= 0 || ReservedSeats < count)
                return false;

            AvailableSeats += count;
            return true;
        }

        public bool ChangeTotalSeats(int count)
        {
            if (count <= 0)
                throw new ValidationException("Количество доступных мест должно быть больше 0");

            var reserved = ReservedSeats;
            if (reserved > count)
                throw new ValidationException("На данное событие забронировано больше мест, чем новое количество мест");

            var delta = count - TotalSeats;
            TotalSeats = count;
            AvailableSeats -= delta;
            return true;
        }
    }
}
