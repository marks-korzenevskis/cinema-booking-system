namespace CinemaBookingSystem.ViewModels.SeatSelection
{
    public class SeatSelectionViewModel
    {
        // Screening information
        public int ScreeningId { get; set; }

        public string MovieTitle { get; set; } = string.Empty;

        public string? PosterUrl { get; set; }

        public string CinemaHallName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        // Pricing
        public decimal StandardPrice { get; set; }

        public decimal VipPrice { get; set; }

        // Seat layout
        public List<SeatRowViewModel> Rows { get; set; } = new();
    }
}