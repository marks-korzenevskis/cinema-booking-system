using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.Models.Entities
{
    public class Seat
    {
        public int Id { get; set; }

        public int CinemaHallId { get; set; }

        [Required]
        [MaxLength(5)]
        public string RowNumber { get; set; } = string.Empty;

        [Range(1, 100)]
        public int SeatNumber { get; set; }

        public SeatType SeatType { get; set; } = SeatType.Standard;

        public bool IsActive { get; set; } = true;

        public CinemaHall CinemaHall { get; set; } = null!;
        public ICollection<OrderItem> OrderItems { get; set; }
            = new List<OrderItem>();
        public ICollection<SeatHold> SeatHolds { get; set; }
            = new List<SeatHold>();
    }
}
