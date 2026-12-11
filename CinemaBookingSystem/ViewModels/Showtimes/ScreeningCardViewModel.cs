namespace CinemaBookingSystem.ViewModels.Showtimes
{
    public class ScreeningCardViewModel
    {
        public int MovieId { get; set; }
        public int ScreeningId { get; set; }

        // Movie information
        public string MovieTitle { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public int ReleaseYear { get; set; }
        public string AgeRating { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public List<string> Genres { get; set; } = new();

        // Screening information
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string CinemaHallName { get; set; } = string.Empty;

        // Pricing
        public decimal StandardPrice { get; set; }
        public decimal VipPrice { get; set; }

        // Seat availability
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
    }
}
