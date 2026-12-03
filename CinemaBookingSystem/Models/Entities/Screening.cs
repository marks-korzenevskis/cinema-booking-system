using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.Models.Entities
{
    public class Screening
    {
        public int Id { get; set; }

        public int MovieId { get; set; }

        public int CinemaHallId { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        [Range(0.01, 1000)]
        public decimal StandardPrice { get; set; }

        [Range(0.01, 1000)]
        public decimal VipPrice { get; set; }

        public bool IsActive { get; set; } = true;

        public Movie Movie { get; set; } = null!;

        public CinemaHall CinemaHall { get; set; } = null!;
        public ICollection<OrderItem> OrderItems { get; set; }
            = new List<OrderItem>();
        public ICollection<SeatHold> SeatHolds { get; set; }
            = new List<SeatHold>();
    }
}
