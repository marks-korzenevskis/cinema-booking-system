using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.Models.Entities
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int ScreeningId { get; set; }

        public int SeatId { get; set; }

        [Range(0.01, 1000)]
        public decimal Price { get; set; }

        public Order Order { get; set; } = null!;

        public Screening Screening { get; set; } = null!;

        public Seat Seat { get; set; } = null!;
    }
}
