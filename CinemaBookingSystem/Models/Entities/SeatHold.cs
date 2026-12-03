namespace CinemaBookingSystem.Models.Entities
{
    public class SeatHold
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public int ScreeningId { get; set; }

        public int SeatId { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public ApplicationUser User { get; set; } = null!;

        public Screening Screening { get; set; } = null!;

        public Seat Seat { get; set; } = null!;
    }
}
